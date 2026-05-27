using Discord;
using LibEvents.Entities;

namespace LibEvents.Discord;

/// <summary>
/// Construye el <see cref="Embed"/> de Discord para un <see cref="GuildEvent"/>.
/// Separado de <see cref="DiscordBotService"/> para poder testearlo sin cliente real.
/// </summary>
public static class EventEmbedHelper
{
    private const uint ColorCyan = 0x00B4D8;

    public static Embed Build(
        GuildEvent ev,
        IEnumerable<EventParticipant> participants,
        DiscordInteractionMode mode = DiscordInteractionMode.Buttons)
    {
        var participantList = participants.ToList();

        var builder = new EmbedBuilder()
            .WithTitle($"📅  {ev.Name}")
            .WithColor(new Color(ColorCyan))
            .WithFooter(mode == DiscordInteractionMode.Buttons
                ? "Usa los botones para inscribirte"
                : "Reacciona con el emoji de tu rol para inscribirte");

        if (!string.IsNullOrWhiteSpace(ev.Description))
            builder.WithDescription(ev.Description);

        // Fecha/hora
        if (ev.ScheduledAt is { } dt)
        {
            var utc = DateTime.SpecifyKind(dt, DateTimeKind.Utc);
            var unix = new DateTimeOffset(utc).ToUnixTimeSeconds();

            builder.AddField(
                "🕐 Hora del evento",
                $"🌍 **Albion (UTC):** `{utc:HH:mm}`\n" +
                $"👤 **Tu hora local:** <t:{unix}:F>\n" +
                $"⏳ <t:{unix}:R>",
                inline: false);
        }

        // Composición con conteo de confirmados
        if (ev.BuildGroup?.Slots is { Count: > 0 } slots)
        {
            var lines = slots
                .OrderBy(s => s.SortOrder)
                .Select(s =>
                {
                    var members   = participantList.Where(p => p.BuildId == s.BuildId).ToList();
                    var emoji     = s.Emoji ?? "▪️";
                    var name      = s.Build?.Name ?? "—";
                    var names     = members.Count > 0
                        ? "  —  " + string.Join(", ", members.Select(p => $"<@{p.DiscordUserId}>"))
                        : "";
                    return $"{emoji}  **{name}**  —  {members.Count}/{s.Quantity}{names}";
                });

            builder.AddField("⚔️  Composición", string.Join("\n", lines), inline: false);
        }

        return builder.Build();
    }

    /// <summary>
    /// Construye el <see cref="MessageComponent"/> con botones de slot para el evento.
    /// Los botones de slot se deshabilitan cuando el slot llega a su capacidad máxima.
    /// El botón ✖ (leave) siempre está habilitado.
    /// </summary>
    public static MessageComponent BuildComponents(
        GuildEvent ev,
        IEnumerable<EventParticipant> participants)
    {
        var participantList = participants.ToList();
        var cb              = new ComponentBuilder();

        if (ev.BuildGroup?.Slots is { Count: > 0 } slots)
        {
            var orderedSlots = slots.OrderBy(s => s.SortOrder).ToList();
            for (var i = 0; i < orderedSlots.Count; i++)
            {
                var slot   = orderedSlots[i];
                var count  = participantList.Count(p => p.BuildId == slot.BuildId);
                var isFull = count >= slot.Quantity;

                cb.WithButton(
                    label:    slot.Emoji ?? "▪️",
                    customId: $"slot:join:{ev.Id}:{slot.Id}",
                    style:    ButtonStyle.Secondary,
                    disabled: isFull,
                    row:      i / 4);          // 4 slots per row, room left for ✖
            }

            // Leave button goes in the same row as the last slot batch.
            var leaveRow = (orderedSlots.Count - 1) / 4;
            cb.WithButton(
                label:    "✖",
                customId: $"slot:leave:{ev.Id}",
                style:    ButtonStyle.Danger,
                row:      leaveRow);
        }
        else
        {
            cb.WithButton(
                label:    "✖",
                customId: $"slot:leave:{ev.Id}",
                style:    ButtonStyle.Danger,
                row:      0);
        }

        return cb.Build();
    }

    /// <summary>
    /// Devuelve los emojis únicos (unicode) de los builds del evento,
    /// para añadirlos como reacciones al mensaje.
    /// </summary>
    public static IEnumerable<string> GetSlotEmojis(GuildEvent ev)
        => ev.BuildGroup?.Slots
               .Where(s => !string.IsNullOrWhiteSpace(s.Emoji))
               .Select(s => s.Emoji!)
               .Distinct()
           ?? [];
}
