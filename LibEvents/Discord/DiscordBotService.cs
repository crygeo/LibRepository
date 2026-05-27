using Discord;
using Discord.WebSocket;
using LibEvents.Data;
using LibEvents.Entities;
using Microsoft.EntityFrameworkCore;

namespace LibEvents.Discord;

/// <summary>
/// Servicio singleton que gestiona el cliente Discord del bot.
///
/// Responsabilidades:
///   • Conectar / desconectar el bot con un token configurable.
///   • Publicar eventos como embeds en un canal de texto.
///   • Escuchar reacciones para registrar participantes (inscripciones).
///   • Actualizar el embed cuando cambia el conteo de inscritos.
/// </summary>
public sealed class DiscordBotService : IAsyncDisposable
{
    private readonly IDbContextFactory<EventsDbContext> _factory;
    private DiscordSocketClient? _client;
    private bool _running;
    private bool _ready;

    /// <summary>
    /// Modo de interacción activo. Debe establecerse ANTES de llamar a <see cref="StartAsync"/>.
    /// </summary>
    public DiscordInteractionMode InteractionMode { get; set; } = DiscordInteractionMode.Buttons;

    /// <summary>Disparado cuando la participación de un evento cambia (para refrescar la UI).</summary>
    public event Action<int>? ParticipationChanged;   // arg = EventId

    /// <summary>Disparado cuando el gateway emite Ready y los datos de guild están disponibles.</summary>
    public event Action? Ready;

    /// <summary>
    /// Disparado cuando ocurre un error en un handler de fondo (reacciones, botones, embed).
    /// El mensaje es legible para el usuario. Suscriptores deben marshalear al hilo UI si es necesario.
    /// </summary>
    public event Action<string>? ErrorOccurred;

    /// <summary>True si el bot ha recibido el evento Ready (guilds cargados).</summary>
    public bool IsReady => _ready;

    /// <summary>Estado de conexión legible para la UI.</summary>
    public string StatusText { get; private set; } = "Desconectado";
    public event Action? StatusChanged;

    // ── Constructor ───────────────────────────────────────────────────────────

    public DiscordBotService(IDbContextFactory<EventsDbContext> factory)
        => _factory = factory;

    // ── Lifecycle ─────────────────────────────────────────────────────────────

    /// <summary>
    /// Conecta el bot con el token dado.
    /// Llama a <see cref="StopAsync"/> antes si ya había una conexión.
    /// </summary>
    public async Task StartAsync(string token)
    {
        if (string.IsNullOrWhiteSpace(token)) return;

        await StopAsync();

        _client = new DiscordSocketClient(new DiscordSocketConfig
        {
            GatewayIntents = GatewayIntents.Guilds
                           | GatewayIntents.GuildMessageReactions,
            LogLevel       = LogSeverity.Warning,
        });

        _client.Connected    += () => { SetStatus("Conectado ✓"); return Task.CompletedTask; };
        _client.Disconnected += _ => { SetStatus("Desconectado"); return Task.CompletedTask; };
        _client.Ready += () =>
        {
            _ready = true;
            Ready?.Invoke();
            return Task.CompletedTask;
        };
        if (InteractionMode == DiscordInteractionMode.Reactions)
        {
            _client.ReactionAdded   += OnReactionAdded;
            _client.ReactionRemoved += OnReactionRemoved;
        }
        else // Buttons
        {
            _client.InteractionCreated += OnInteractionCreated;
        }

        await _client.LoginAsync(TokenType.Bot, token.Trim());
        await _client.StartAsync();
        _running = true;
        SetStatus("Conectando…");
    }

    public async Task StopAsync()
    {
        if (_client is null) return;
        _running = false;
        _ready   = false;
        _client.ReactionAdded      -= OnReactionAdded;
        _client.ReactionRemoved    -= OnReactionRemoved;
        _client.InteractionCreated -= OnInteractionCreated;
        await _client.StopAsync();
        await _client.DisposeAsync();
        _client = null;
        SetStatus("Desconectado");
    }

    public bool IsConnected
        => _client?.ConnectionState == ConnectionState.Connected;

    // ── Guilds y canales (para configuración) ────────────────────────────────

    /// <summary>Devuelve los servidores donde está el bot (requiere <see cref="IsReady"/>).</summary>
    public IReadOnlyList<(ulong Id, string Name)> GetGuilds()
    {
        EnsureConnected();
        return _client!.Guilds.Select(g => (g.Id, g.Name)).ToList();
    }

    /// <summary>Devuelve los canales de texto de un servidor.</summary>
    public IReadOnlyList<(ulong Id, string Name, int Position)> GetTextChannels(ulong guildId)
    {
        EnsureConnected();
        var guild = _client!.GetGuild(guildId)
            ?? throw new InvalidOperationException($"Guild {guildId} no encontrado.");
        return guild.TextChannels.Select(c => (c.Id, c.Name, c.Position)).ToList();
    }

    // ── Publicar evento ───────────────────────────────────────────────────────

    /// <summary>
    /// Publica el evento en el canal indicado.
    /// Actualiza <see cref="GuildEvent.DiscordMessageId"/> y <see cref="GuildEvent.DiscordChannelId"/>
    /// y persiste los cambios.
    /// </summary>
    public async Task PublishEventAsync(GuildEvent ev, ulong channelId)
    {
        EnsureConnected();

        var channel = await _client!.GetChannelAsync(channelId) as ITextChannel
            ?? throw new InvalidOperationException($"Canal {channelId} no encontrado o no es de texto.");

        // Cargar participantes actuales
        await using var db = await _factory.CreateDbContextAsync();
        var participants = await db.EventParticipants
            .Where(p => p.EventId == ev.Id)
            .ToListAsync();

        var embed = EventEmbedHelper.Build(ev, participants, InteractionMode);

        IUserMessage message;
        if (InteractionMode == DiscordInteractionMode.Buttons)
        {
            var components = EventEmbedHelper.BuildComponents(ev, participants);
            message = await channel.SendMessageAsync(
                text:       "@everyone",
                embed:      embed,
                components: components,
                allowedMentions: AllowedMentions.All);
        }
        else
        {
            message = await channel.SendMessageAsync(text: "@everyone", embed: embed);

            // Añadir reacciones por cada emoji de build único
            foreach (var emoji in EventEmbedHelper.GetSlotEmojis(ev))
            {
                try { await message.AddReactionAsync(new Emoji(emoji)); }
                catch { /* emoji no válido en Discord, ignorar */ }
            }
        }

        // Persistir IDs
        ev.DiscordMessageId = message.Id;
        ev.DiscordChannelId = channelId;

        var evDb = await db.GuildEvents.FindAsync(ev.Id);
        if (evDb is not null)
        {
            evDb.DiscordMessageId = message.Id;
            evDb.DiscordChannelId = channelId;
            await db.SaveChangesAsync();
        }
    }

    /// <summary>
    /// Edita el embed a "En curso": quita composición y botones.
    /// Llamar justo después de Preparation → Running.
    /// </summary>
    public async Task UpdateEmbedToRunningAsync(GuildEvent ev)
    {
        if (!ev.IsPublished || ev.DiscordChannelId is null) return;
        if (_client is null || !IsConnected) return;

        try
        {
            await using var db = await _factory.CreateDbContextAsync();
            var participants = await db.EventParticipants
                .Where(p => p.EventId == ev.Id)
                .ToListAsync();

            if (await _client.GetChannelAsync(ev.DiscordChannelId.Value) is not ITextChannel ch) return;
            if (await ch.GetMessageAsync(ev.DiscordMessageId!.Value) is not IUserMessage msg) return;

            await msg.ModifyAsync(p =>
            {
                p.Embed      = EventEmbedHelper.Build(ev, participants, InteractionMode);
                p.Components = new ComponentBuilder().Build();
            });
        }
        catch (Exception ex)
        {
            NotifyError($"Error al actualizar embed a En Curso (evento {ev.Id}).", ex);
        }
    }

    /// <summary>
    /// Edita el embed al resumen final: duración, descripción, participantes.
    /// El embed permanece visible hasta que CloseEvent lo elimine.
    /// Llamar justo después de Running/Paused → Finished.
    /// </summary>
    public async Task UpdateEmbedToFinishedAsync(GuildEvent ev)
    {
        if (!ev.IsPublished || ev.DiscordChannelId is null) return;
        if (_client is null || !IsConnected) return;

        try
        {
            await using var db = await _factory.CreateDbContextAsync();
            var participantCount = await db.EventParticipants
                .CountAsync(p => p.EventId == ev.Id);

            if (await _client.GetChannelAsync(ev.DiscordChannelId.Value) is not ITextChannel ch) return;
            if (await ch.GetMessageAsync(ev.DiscordMessageId!.Value) is not IUserMessage msg) return;

            await msg.ModifyAsync(p =>
            {
                p.Embed      = EventEmbedHelper.BuildFinishedSummary(ev, participantCount);
                p.Components = new ComponentBuilder().Build();
            });
        }
        catch (Exception ex)
        {
            NotifyError($"Error al actualizar embed a Finalizado (evento {ev.Id}).", ex);
        }
    }

    /// <summary>Elimina el mensaje del canal y limpia los IDs del evento.</summary>
    public async Task UnpublishEventAsync(GuildEvent ev)
    {
        if (ev.DiscordMessageId is null || ev.DiscordChannelId is null) return;
        EnsureConnected();

        if (await _client!.GetChannelAsync(ev.DiscordChannelId.Value) is ITextChannel ch)
        {
            try { await ch.DeleteMessageAsync(ev.DiscordMessageId.Value); } catch { }
        }

        await using var db = await _factory.CreateDbContextAsync();
        var evDb = await db.GuildEvents.FindAsync(ev.Id);
        if (evDb is not null)
        {
            evDb.DiscordMessageId = null;
            evDb.DiscordChannelId = null;
            await db.SaveChangesAsync();
        }

        ev.DiscordMessageId = null;
        ev.DiscordChannelId = null;
    }

    // ── Reacciones ────────────────────────────────────────────────────────────

    private async Task OnReactionAdded(
        Cacheable<IUserMessage, ulong> msgCache,
        Cacheable<IMessageChannel, ulong> _,
        SocketReaction reaction)
    {
        if (!_running) return;
        if (reaction.UserId == _client!.CurrentUser.Id) return;   // ignorar bot
        await HandleReaction(reaction, added: true);
    }

    private async Task OnReactionRemoved(
        Cacheable<IUserMessage, ulong> msgCache,
        Cacheable<IMessageChannel, ulong> _,
        SocketReaction reaction)
    {
        if (!_running) return;
        if (reaction.UserId == _client!.CurrentUser.Id) return;
        await HandleReaction(reaction, added: false);
    }

    private async Task OnInteractionCreated(SocketInteraction interaction)
    {
        if (!_running) return;
        if (interaction is not SocketMessageComponent component) return;

        var parts = component.Data.CustomId.Split(':');

        // Route to the correct handler. Each handler is responsible for calling
        // either UpdateAsync (success — updates the embed in-place, zero new messages)
        // or RespondAsync(ephemeral:true) (error — one dismissible message).
        switch (parts.Length >= 3 ? $"{parts[0]}:{parts[1]}" : "")
        {
            case "slot:join" when parts.Length == 4
                               && int.TryParse(parts[2], out var joinEventId)
                               && int.TryParse(parts[3], out var joinSlotId):
                await HandleButtonJoinAsync(component, joinEventId, joinSlotId);
                break;

            case "slot:leave" when parts.Length == 3
                                && int.TryParse(parts[2], out var leaveEventId):
                await HandleButtonLeaveAsync(component, leaveEventId);
                break;

            default:
                await component.RespondAsync("Acción no reconocida.", ephemeral: true);
                break;
        }
    }

    private async Task HandleButtonJoinAsync(
        SocketMessageComponent component,
        int                    eventId,
        int                    slotId)
    {
        try
        {
            await HandleButtonJoinCoreAsync(component, eventId, slotId);
        }
        catch (Exception ex)
        {
            NotifyError($"Error al procesar inscripción en evento {eventId}.", ex);
            try { await component.RespondAsync("Ocurrió un error interno. Inténtalo de nuevo.", ephemeral: true); }
            catch { /* interacción ya respondida — ignorar */ }
        }
    }

    private async Task HandleButtonJoinCoreAsync(
        SocketMessageComponent component,
        int                    eventId,
        int                    slotId)
    {
        await using var db = await _factory.CreateDbContextAsync();

        var ev = await db.GuildEvents
            .Include(e => e.BuildGroup)
                .ThenInclude(g => g!.Slots)
                    .ThenInclude(s => s.Build)
            .FirstOrDefaultAsync(e => e.Id == eventId);

        if (ev is null || !ev.IsPublished)
        {
            await component.RespondAsync("Este evento ya no está activo.", ephemeral: true);
            return;
        }

        var slot = ev.BuildGroup?.Slots.FirstOrDefault(s => s.Id == slotId);
        if (slot is null)
        {
            await component.RespondAsync("Este slot ya no existe.", ephemeral: true);
            return;
        }

        var participants = await db.EventParticipants
            .Where(p => p.EventId == eventId)
            .ToListAsync();

        var existing = participants.FirstOrDefault(p => p.DiscordUserId == component.User.Id);

        // Already in this exact slot — nothing to do.
        if (existing?.BuildId == slot.BuildId)
        {
            await component.RespondAsync("Ya estás inscrito en este rol.", ephemeral: true);
            return;
        }

        // Capacity check (re-verified server-side regardless of button state).
        var occupiedCount = participants.Count(p => p.BuildId == slot.BuildId);
        if (occupiedCount >= slot.Quantity)
        {
            await component.RespondAsync("Este rol ya está lleno.", ephemeral: true);
            return;
        }

        // Remove previous role if switching.
        if (existing is not null)
            db.EventParticipants.Remove(existing);

        // Resolve server nickname (requires SocketGuildUser; falls back to null if not cached).
        var guildUser = component.Channel is SocketGuildChannel gc
            ? gc.Guild.GetUser(component.User.Id)
            : null;

        db.EventParticipants.Add(new EventParticipant
        {
            EventId         = eventId,
            DiscordUserId   = component.User.Id,
            DiscordUsername = component.User.Username,
            DiscordNickname = guildUser?.Nickname,
            BuildId         = slot.BuildId,
            JoinedAt        = DateTime.UtcNow,
        });
        await db.SaveChangesAsync();

        // Reload participants after the write so the embed reflects the new state.
        var updated = await db.EventParticipants
            .Where(p => p.EventId == eventId)
            .ToListAsync();

        // UpdateAsync ACKs the interaction AND updates the embed in one call — no new message.
        await component.UpdateAsync(p =>
        {
            p.Embed      = EventEmbedHelper.Build(ev, updated, InteractionMode);
            p.Components = EventEmbedHelper.BuildComponents(ev, updated);
        });

        ParticipationChanged?.Invoke(ev.Id);
    }

    private async Task HandleButtonLeaveAsync(
        SocketMessageComponent component,
        int                    eventId)
    {
        try
        {
            await HandleButtonLeaveCoreAsync(component, eventId);
        }
        catch (Exception ex)
        {
            NotifyError($"Error al procesar baja en evento {eventId}.", ex);
            try { await component.RespondAsync("Ocurrió un error interno. Inténtalo de nuevo.", ephemeral: true); }
            catch { /* interacción ya respondida — ignorar */ }
        }
    }

    private async Task HandleButtonLeaveCoreAsync(
        SocketMessageComponent component,
        int                    eventId)
    {
        await using var db = await _factory.CreateDbContextAsync();

        var ev = await db.GuildEvents
            .Include(e => e.BuildGroup)
                .ThenInclude(g => g!.Slots)
                    .ThenInclude(s => s.Build)
            .FirstOrDefaultAsync(e => e.Id == eventId);

        if (ev is null || !ev.IsPublished)
        {
            await component.RespondAsync("Este evento ya no está activo.", ephemeral: true);
            return;
        }

        var existing = await db.EventParticipants
            .FirstOrDefaultAsync(p => p.EventId      == eventId
                                   && p.DiscordUserId == component.User.Id);

        if (existing is null)
        {
            await component.RespondAsync("No estás inscrito en este evento.", ephemeral: true);
            return;
        }

        db.EventParticipants.Remove(existing);
        await db.SaveChangesAsync();

        var updated = await db.EventParticipants
            .Where(p => p.EventId == eventId)
            .ToListAsync();

        await component.UpdateAsync(p =>
        {
            p.Embed      = EventEmbedHelper.Build(ev, updated, InteractionMode);
            p.Components = EventEmbedHelper.BuildComponents(ev, updated);
        });

        ParticipationChanged?.Invoke(ev.Id);
    }

    private async Task HandleReaction(SocketReaction reaction, bool added)
    {
        try
        {
            await HandleReactionCoreAsync(reaction, added);
        }
        catch (Exception ex)
        {
            NotifyError("Error al procesar reacción de Discord.", ex);
        }
    }

    private async Task HandleReactionCoreAsync(SocketReaction reaction, bool added)
    {
        await using var db = await _factory.CreateDbContextAsync();

        // Encontrar evento por DiscordMessageId
        var ev = await db.GuildEvents
            .Include(e => e.BuildGroup)
                .ThenInclude(g => g!.Slots)
                    .ThenInclude(s => s.Build)
            .FirstOrDefaultAsync(e => e.DiscordMessageId == reaction.MessageId);

        if (ev is null) return;

        // Encontrar el slot que corresponde al emoji reaccionado
        var emojiName = reaction.Emote.Name;
        var slot      = ev.BuildGroup?.Slots
            .FirstOrDefault(s => s.Emoji == emojiName);

        int? buildId = slot?.BuildId;

        if (added)
        {
            // Un usuario solo puede tener un rol por evento.
            // Si ya reaccionó a otro emoji, se cambia su rol automáticamente.
            var previous = await db.EventParticipants
                .Where(p => p.EventId == ev.Id && p.DiscordUserId == reaction.UserId)
                .ToListAsync();

            // Ya tiene exactamente este rol → sin cambios
            if (previous.Count == 1 && previous[0].BuildId == buildId) return;

            if (previous.Count > 0)
            {
                // Remove the user's old reaction so the slot doesn't appear occupied
                // to other users after a role switch. Best-effort: failures are logged
                // but never abort the participant update.
                if (previous[0].BuildId is { } oldBuildId)
                {
                    var oldSlot = ev.BuildGroup?.Slots
                        .FirstOrDefault(s => s.BuildId == oldBuildId);

                    if (oldSlot?.Emoji is { } oldEmoji
                        && ev.DiscordChannelId.HasValue
                        && ev.DiscordMessageId.HasValue)
                    {
                        try
                        {
                            var ch = await _client!.GetChannelAsync(ev.DiscordChannelId.Value)
                                         as ITextChannel;
                            if (ch is not null
                                && await ch.GetMessageAsync(ev.DiscordMessageId.Value)
                                       is IUserMessage msg)
                            {
                                await msg.RemoveReactionAsync(new Emoji(oldEmoji), reaction.UserId);
                            }
                        }
                        catch (Exception ex)
                        {
                            // Best-effort: log but never abort the participant update.
                            Console.Error.WriteLine(
                                $"[DiscordBotService] RemoveReactionAsync failed: {ex.Message}");
                        }
                    }
                }

                db.EventParticipants.RemoveRange(previous);
                await db.SaveChangesAsync();
            }

            var username = reaction.User.IsSpecified
                ? reaction.User.Value.Username
                : reaction.UserId.ToString();

            // Resolve server nickname for historical tracking.
            var guildCh  = ev.DiscordChannelId.HasValue
                ? _client!.GetChannel(ev.DiscordChannelId.Value) as SocketGuildChannel
                : null;
            var nickname = guildCh?.Guild.GetUser(reaction.UserId)?.Nickname;

            db.EventParticipants.Add(new EventParticipant
            {
                EventId         = ev.Id,
                DiscordUserId   = reaction.UserId,
                DiscordUsername = username,
                DiscordNickname = nickname,
                BuildId         = buildId,
                JoinedAt        = DateTime.UtcNow,
            });
            await db.SaveChangesAsync();
        }
        else
        {
            // Retirar reacción: eliminar solo si tiene este rol específico
            var existingParticipant = await db.EventParticipants
                .FirstOrDefaultAsync(p => p.EventId      == ev.Id
                                       && p.DiscordUserId == reaction.UserId
                                       && p.BuildId       == buildId);

            if (existingParticipant is null) return;

            db.EventParticipants.Remove(existingParticipant);
            await db.SaveChangesAsync();
        }

        // Actualizar embed en Discord
        await RefreshEmbedAsync(ev, db);

        ParticipationChanged?.Invoke(ev.Id);
    }

    private async Task RefreshEmbedAsync(GuildEvent ev, EventsDbContext db)
    {
        if (ev.DiscordMessageId is null || ev.DiscordChannelId is null) return;

        try
        {
            var participants = await db.EventParticipants
                .Where(p => p.EventId == ev.Id)
                .ToListAsync();

            if (await _client!.GetChannelAsync(ev.DiscordChannelId.Value) is not ITextChannel ch) return;
            if (await ch.GetMessageAsync(ev.DiscordMessageId.Value) is not IUserMessage msg) return;

            await msg.ModifyAsync(p =>
            {
                p.Embed = EventEmbedHelper.Build(ev, participants, InteractionMode);
                if (InteractionMode == DiscordInteractionMode.Buttons)
                    p.Components = EventEmbedHelper.BuildComponents(ev, participants);
            });
        }
        catch (Exception ex)
        {
            // Fallo silencioso en la UI de Discord — solo log, no notificar al usuario.
            Console.Error.WriteLine($"[DiscordBot] RefreshEmbedAsync falló para evento {ev.Id}: {ex.Message}");
        }
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private void EnsureConnected()
    {
        if (_client is null || !IsConnected)
            NotifyError("El bot de Discord no está conectado.");
    }

    private void SetStatus(string text)
    {
        StatusText = text;
        StatusChanged?.Invoke();
    }

    /// <summary>
    /// Registra el error en consola y notifica a los suscriptores de <see cref="ErrorOccurred"/>.
    /// Siempre seguro de llamar desde cualquier hilo.
    /// </summary>
    private void NotifyError(string userMessage, Exception? ex = null)
    {
        Console.Error.WriteLine(ex is not null
            ? $"[DiscordBot] {userMessage} — {ex}"
            : $"[DiscordBot] {userMessage}");

        ErrorOccurred?.Invoke(userMessage);
    }

    public async ValueTask DisposeAsync() => await StopAsync();
}
