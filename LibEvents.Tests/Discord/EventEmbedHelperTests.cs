using Discord;
using LibEvents.Discord;
using LibEvents.Entities;

namespace LibEvents.Tests.Discord;

public class EventEmbedHelperTests
{
    private static GuildEvent MakeEvent(
        int eventId,
        params (int slotId, int buildId, string emoji, int quantity)[] slots)
    {
        var slotList = slots
            .Select((s, i) => new BuildGroupSlot
            {
                Id           = s.slotId,
                BuildGroupId = 1,
                BuildId      = s.buildId,
                Emoji        = s.emoji,
                Quantity     = s.quantity,
                SortOrder    = i,
            })
            .ToList<BuildGroupSlot>();

        return new GuildEvent
        {
            Id         = eventId,
            Name       = "Test Event",
            BuildGroup = new BuildGroup { Id = 1, Slots = slotList },
        };
    }

    private static List<ButtonComponent> GetButtons(MessageComponent components)
        => components.Components
            .SelectMany(row => row.Components)
            .OfType<ButtonComponent>()
            .ToList();

    [Fact]
    public void BuildComponents_NoParticipants_AllSlotButtonsEnabled()
    {
        var ev         = MakeEvent(1, (1, 10, "🗡️", 2), (2, 20, "🛡️", 1));
        var components = EventEmbedHelper.BuildComponents(ev, []);
        var buttons    = GetButtons(components);

        Assert.Equal(3, buttons.Count); // 2 slots + 1 leave
        Assert.False(buttons[0].IsDisabled); // 🗡️ — 0/2
        Assert.False(buttons[1].IsDisabled); // 🛡️ — 0/1
    }

    [Fact]
    public void BuildComponents_SlotAtCapacity_DisablesThatButton()
    {
        var ev = MakeEvent(1, (1, 10, "🗡️", 1), (2, 20, "🛡️", 2));
        var participants = new List<EventParticipant>
        {
            new() { EventId = 1, BuildId = 10, DiscordUserId = 111 },
        };

        var buttons = GetButtons(EventEmbedHelper.BuildComponents(ev, participants));

        Assert.True(buttons[0].IsDisabled);  // 🗡️ — 1/1, full
        Assert.False(buttons[1].IsDisabled); // 🛡️ — 0/2
    }

    [Fact]
    public void BuildComponents_LeaveButton_NeverDisabled()
    {
        var ev = MakeEvent(1, (1, 10, "🗡️", 1));
        var participants = new List<EventParticipant>
        {
            new() { EventId = 1, BuildId = 10, DiscordUserId = 111 },
        };

        var buttons  = GetButtons(EventEmbedHelper.BuildComponents(ev, participants));
        var leaveBtn = buttons.Last();

        Assert.False(leaveBtn.IsDisabled);
        Assert.Equal(ButtonStyle.Danger, leaveBtn.Style);
    }

    [Fact]
    public void BuildComponents_CustomIds_EncodeEventAndSlotIds()
    {
        var ev      = MakeEvent(99, (42, 10, "💚", 1));
        var buttons = GetButtons(EventEmbedHelper.BuildComponents(ev, []));

        Assert.Equal("slot:join:99:42", buttons[0].CustomId);
        Assert.Equal("slot:leave:99",   buttons[1].CustomId);
    }

    [Fact]
    public void BuildComponents_NoSlots_OnlyLeaveButtonPresent()
    {
        var ev      = new GuildEvent { Id = 5, Name = "Empty" };
        var buttons = GetButtons(EventEmbedHelper.BuildComponents(ev, []));

        Assert.Single(buttons);
        Assert.Equal("slot:leave:5", buttons[0].CustomId);
    }

    [Fact]
    public void BuildComponents_NullBuildIdParticipant_DoesNotCountTowardCapacity()
    {
        // A participant with BuildId = null (generic interest) must not fill any slot.
        var ev = MakeEvent(1, (1, 10, "🗡️", 1));
        var participants = new List<EventParticipant>
        {
            new() { EventId = 1, BuildId = null, DiscordUserId = 999 },
        };

        var buttons = GetButtons(EventEmbedHelper.BuildComponents(ev, participants));

        Assert.False(buttons[0].IsDisabled); // 🗡️ capacity = 1, null participant doesn't count
    }
}
