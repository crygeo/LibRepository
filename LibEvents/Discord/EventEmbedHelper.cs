using Discord;
using LibEvents.Entities;

namespace LibEvents.Discord;

/// <summary>
/// Construye embeds y componentes de Discord para eventos.
/// Separado del bot service para facilitar testing y reutilización.
/// </summary>
public static class EventEmbedHelper
{
    // ─────────────────────────────────────────────────────────────
    // Colors
    // ─────────────────────────────────────────────────────────────

    private const uint ColorBlue   = 0x00B4D8;
    private const uint ColorYellow = 0xF1C40F;
    private const uint ColorGreen  = 0x2ECC71;
    private const uint ColorOrange = 0xE67E22;
    private const uint ColorRed    = 0xE74C3C;
    private const uint ColorGray   = 0x95A5A6;

    // ─────────────────────────────────────────────────────────────
    // Public API
    // ─────────────────────────────────────────────────────────────

    public static Embed Build(
        GuildEvent ev,
        IEnumerable<EventParticipant> participants,
        DiscordInteractionMode mode = DiscordInteractionMode.Buttons)
    {
        var participantList = participants.ToList();

        var inscriptionOpen = ev.Status == EventStatus.Preparation;

        var footer = inscriptionOpen
            ? (mode == DiscordInteractionMode.Buttons
                ? "🎮 Usa los botones para inscribirte"
                : "🎮 Reacciona con el emoji de tu rol")
            : "🔒 Las inscripciones están cerradas";

        var builder = new EmbedBuilder()
            .WithTitle($"📅 {ev.Name}")
            .WithColor(GetEventColor(ev))
            .WithCurrentTimestamp()
            .WithFooter(footer);

        if (!string.IsNullOrWhiteSpace(ev.Description))
            builder.WithDescription($"{ev.Description}\n━━━━━━━━━━━━━━━━━━");

        AddStatusField(builder, ev);
        AddScheduleField(builder, ev);

        // Composición solo durante inscripciones abiertas
        if (inscriptionOpen)
            AddCompositionField(builder, ev, participantList);

        return builder.Build();
    }

    /// <summary>
    /// Embed de resumen para cuando el evento pasa a Finalizado.
    /// Muestra duración, descripción y total de participantes.
    /// </summary>
    public static Embed BuildFinishedSummary(GuildEvent ev, int participantCount)
    {
        var elapsed = ev.ElapsedBeforePause;

        var builder = new EmbedBuilder()
            .WithTitle($"✅ {ev.Name} — Finalizado")
            .WithColor(new Color(ColorGreen))
            .WithCurrentTimestamp()
            .WithFooter("Evento finalizado");

        if (!string.IsNullOrWhiteSpace(ev.Description))
            builder.WithDescription($"{ev.Description}\n━━━━━━━━━━━━━━━━━━");

        builder.AddField("📌 Estado",      "🔵 **Finalizado**",                       inline: true);
        builder.AddField("⏱️ Duración",    $"`{elapsed:hh\\:mm\\:ss}`",               inline: true);
        builder.AddField("👥 Participantes",$"`{participantCount}`",                   inline: true);

        return builder.Build();
    }

    /// <summary>
    /// Construye botones de inscripción.
    /// Los slots llenos se deshabilitan.
    /// El botón leave siempre permanece activo.
    /// </summary>
    public static MessageComponent BuildComponents(
        GuildEvent ev,
        IEnumerable<EventParticipant> participants)
    {
        // Botones solo durante Preparation; cualquier otro estado = sin botones
        if (ev.Status != EventStatus.Preparation)
            return new ComponentBuilder().Build();

        var participantList = participants.ToList();
        var cb = new ComponentBuilder();

        if (ev.BuildGroup?.Slots is { Count: > 0 } slots)
        {
            var orderedSlots = slots
                .OrderBy(s => s.SortOrder)
                .ToList();

            for (var i = 0; i < orderedSlots.Count; i++)
            {
                var slot = orderedSlots[i];

                var count = participantList.Count(
                    p => p.BuildId == slot.BuildId);

                var isFull = count >= slot.Quantity;

                cb.WithButton(
                    label: slot.Emoji ?? "▪️",
                    customId: $"slot:join:{ev.Id}:{slot.Id}",
                    style: ButtonStyle.Secondary,
                    disabled: isFull,
                    row: i / 4);
            }

            var leaveRow = (orderedSlots.Count - 1) / 4;

            cb.WithButton(
                label: "✖",
                customId: $"slot:leave:{ev.Id}",
                style: ButtonStyle.Danger,
                row: leaveRow);
        }
        else
        {
            cb.WithButton(
                label: "✖",
                customId: $"slot:leave:{ev.Id}",
                style: ButtonStyle.Danger,
                row: 0);
        }

        return cb.Build();
    }

    /// <summary>
    /// Devuelve emojis únicos para reacciones.
    /// </summary>
    public static IEnumerable<string> GetSlotEmojis(
        GuildEvent ev)
        => ev.BuildGroup?.Slots
               .Where(s => !string.IsNullOrWhiteSpace(s.Emoji))
               .Select(s => s.Emoji!)
               .Distinct()
           ?? [];

    // ─────────────────────────────────────────────────────────────
    // Embed Sections
    // ─────────────────────────────────────────────────────────────

    private static void AddStatusField(
        EmbedBuilder builder,
        GuildEvent ev)
    {
        var statusText = GetEventStatusText(ev);

        builder.AddField(
            "📌 Estado",
            statusText,
            inline: true);
    }

    private static void AddScheduleField(
        EmbedBuilder builder,
        GuildEvent ev)
    {
        if (ev.ScheduledAt is not { } dt)
            return;

        var utc = DateTime.SpecifyKind(
            dt,
            DateTimeKind.Utc);

        var unix = new DateTimeOffset(utc)
            .ToUnixTimeSeconds();

        builder.AddField(
            "🕐 Horario",
            $"🌍 **Albion (UTC)**\n" +
            $"`{utc:dddd HH:mm} UTC`\n\n" +
            $"👤 **Tu hora local**\n" +
            $"<t:{unix}:F>\n\n" +
            $"⏳ **Comienza**\n" +
            $"<t:{unix}:R>",
            inline: false);
    }

    private static void AddCompositionField(
        EmbedBuilder builder,
        GuildEvent ev,
        IReadOnlyList<EventParticipant> participants)
    {
        if (ev.BuildGroup?.Slots is not { Count: > 0 } slots)
            return;

        var orderedSlots = slots
            .OrderBy(s => s.SortOrder)
            .ToList();

        var totalCurrent = participants.Count;
        var totalMax = orderedSlots.Sum(
            s => s.Quantity);

        var lines = orderedSlots.Select(slot =>
        {
            var members = participants
                .Where(p => p.BuildId == slot.BuildId)
                .ToList();

            var emoji = slot.Emoji ?? "▪️";
            var name = slot.Build?.Name ?? "Sin nombre";

            var mentions = members.Count > 0
                ? $"\n└ {string.Join(", ",
                    members.Select(p =>
                        $"<@{p.DiscordUserId}>"))}"
                : "";

            return
                $"{emoji} **{name}** " +
                $"`{members.Count}/{slot.Quantity}`" +
                mentions;
        });

        builder.AddField(
            $"⚔️ Composición ({totalCurrent}/{totalMax})",
            string.Join("\n\n", lines),
            inline: false);
    }

    // ─────────────────────────────────────────────────────────────
    // State visuals
    // ─────────────────────────────────────────────────────────────

    private static Color GetEventColor(GuildEvent ev) => ev.Status switch
    {
        EventStatus.Cancelled   => new Color(ColorRed),
        EventStatus.Closed      => new Color(ColorGray),
        EventStatus.Preparation => new Color(ColorYellow),
        EventStatus.Running     => new Color(ColorGreen),
        EventStatus.Paused      => new Color(ColorOrange),
        EventStatus.Finished    => new Color(ColorBlue),
        _                       => new Color(ColorBlue),
    };

    private static string GetEventStatusText(GuildEvent ev) => ev.Status switch
    {
        EventStatus.Cancelled   => "❌ **Cancelado**",
        EventStatus.Closed      => "✅ **Cerrado**",
        EventStatus.Preparation => "🟡 **Preparación**",
        EventStatus.Running     => "🟢 **En progreso**",
        EventStatus.Paused      => "🟠 **Pausado**",
        EventStatus.Finished    => "🔵 **Listo para cerrar**",
        _                       => "⚪ **Plantilla**",
    };
}