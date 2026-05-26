namespace LibWpfControls.EmojiPicker;

public sealed record EmojiItem(
    string        Value,      // e.g. "😀" — always string, never char (handles ZWJ sequences)
    string        Name,       // e.g. "grinning face"
    EmojiCategory Category,
    string[]      Keywords);  // e.g. ["grinning","face","smile","happy"]
