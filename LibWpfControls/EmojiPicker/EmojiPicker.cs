using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;

namespace LibWpfControls.EmojiPicker;

[TemplatePart(Name = "PART_Toggle",    Type = typeof(ToggleButton))]
[TemplatePart(Name = "PART_Popup",     Type = typeof(Popup))]
[TemplatePart(Name = "PART_SearchBox", Type = typeof(TextBox))]
[TemplatePart(Name = "PART_EmojiList", Type = typeof(ListBox))]
public class EmojiPicker : Control
{
    // ── Template part references ──────────────────────────────────────────────
    private ToggleButton? _toggle;
    private Popup?        _popup;
    private TextBox?      _searchBox;
    private ListBox?      _emojiList;

    // ── Internal state (not exposed as DPs) ───────────────────────────────────
    private readonly ObservableCollection<EmojiItem> _displayedEmojis = [];
    private string _searchText = "";

    // ── Static constructor ────────────────────────────────────────────────────
    static EmojiPicker()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(EmojiPicker),
            new FrameworkPropertyMetadata(typeof(EmojiPicker)));
    }

    // ═══════════════════════════════════════════════════════════════════════════
    // DPs — Contrato mínimo
    // ═══════════════════════════════════════════════════════════════════════════

    public static readonly DependencyProperty SelectedEmojiProperty =
        DependencyProperty.Register(
            nameof(SelectedEmoji), typeof(string), typeof(EmojiPicker),
            new FrameworkPropertyMetadata(
                null,
                FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                OnSelectedEmojiChanged));

    public string? SelectedEmoji
    {
        get => (string?)GetValue(SelectedEmojiProperty);
        set => SetValue(SelectedEmojiProperty, value);
    }

    public static readonly DependencyProperty IsOpenProperty =
        DependencyProperty.Register(
            nameof(IsOpen), typeof(bool), typeof(EmojiPicker),
            new PropertyMetadata(false, OnIsOpenChanged));

    public bool IsOpen
    {
        get => (bool)GetValue(IsOpenProperty);
        set => SetValue(IsOpenProperty, value);
    }

    public static readonly DependencyProperty SelectedCategoryProperty =
        DependencyProperty.Register(
            nameof(SelectedCategory), typeof(EmojiCategory?), typeof(EmojiPicker),
            new PropertyMetadata(EmojiCategory.SmileysAndEmotion, OnSelectedCategoryChanged));

    public EmojiCategory? SelectedCategory
    {
        get => (EmojiCategory?)GetValue(SelectedCategoryProperty);
        set => SetValue(SelectedCategoryProperty, value);
    }

    private static readonly IReadOnlyList<EmojiCategory> _defaultCategories =
        Enum.GetValues<EmojiCategory>().ToList();

    public static readonly DependencyProperty CategoriesProperty =
        DependencyProperty.Register(
            nameof(Categories), typeof(IReadOnlyList<EmojiCategory>), typeof(EmojiPicker),
            new PropertyMetadata(_defaultCategories));

    public IReadOnlyList<EmojiCategory> Categories
    {
        get => (IReadOnlyList<EmojiCategory>)GetValue(CategoriesProperty);
        set => SetValue(CategoriesProperty, value);
    }

    // ═══════════════════════════════════════════════════════════════════════════
    // DPs — Customización visual
    // ═══════════════════════════════════════════════════════════════════════════

    public static readonly DependencyProperty PopupPlacementProperty =
        DependencyProperty.Register(
            nameof(PopupPlacement), typeof(PlacementMode), typeof(EmojiPicker),
            new PropertyMetadata(PlacementMode.Bottom));

    public PlacementMode PopupPlacement
    {
        get => (PlacementMode)GetValue(PopupPlacementProperty);
        set => SetValue(PopupPlacementProperty, value);
    }

    public static readonly DependencyProperty PopupWidthProperty =
        DependencyProperty.Register(
            nameof(PopupWidth), typeof(double), typeof(EmojiPicker),
            new PropertyMetadata(320.0));

    public double PopupWidth
    {
        get => (double)GetValue(PopupWidthProperty);
        set => SetValue(PopupWidthProperty, value);
    }

    public static readonly DependencyProperty PopupHeightProperty =
        DependencyProperty.Register(
            nameof(PopupHeight), typeof(double), typeof(EmojiPicker),
            new PropertyMetadata(360.0));

    public double PopupHeight
    {
        get => (double)GetValue(PopupHeightProperty);
        set => SetValue(PopupHeightProperty, value);
    }

    public static readonly DependencyProperty EmojiSizeProperty =
        DependencyProperty.Register(
            nameof(EmojiSize), typeof(double), typeof(EmojiPicker),
            new PropertyMetadata(22.0));

    public double EmojiSize
    {
        get => (double)GetValue(EmojiSizeProperty);
        set => SetValue(EmojiSizeProperty, value);
    }

    public static readonly DependencyProperty ItemSizeProperty =
        DependencyProperty.Register(
            nameof(ItemSize), typeof(double), typeof(EmojiPicker),
            new PropertyMetadata(36.0));

    public double ItemSize
    {
        get => (double)GetValue(ItemSizeProperty);
        set => SetValue(ItemSizeProperty, value);
    }

    // ═══════════════════════════════════════════════════════════════════════════
    // DPs — Estilos internos (para autores de templates custom)
    // ═══════════════════════════════════════════════════════════════════════════

    public static readonly DependencyProperty SearchBoxStyleProperty =
        DependencyProperty.Register(nameof(SearchBoxStyle), typeof(Style), typeof(EmojiPicker));

    public Style? SearchBoxStyle
    {
        get => (Style?)GetValue(SearchBoxStyleProperty);
        set => SetValue(SearchBoxStyleProperty, value);
    }

    public static readonly DependencyProperty EmojiButtonStyleProperty =
        DependencyProperty.Register(nameof(EmojiButtonStyle), typeof(Style), typeof(EmojiPicker));

    public Style? EmojiButtonStyle
    {
        get => (Style?)GetValue(EmojiButtonStyleProperty);
        set => SetValue(EmojiButtonStyleProperty, value);
    }

    public static readonly DependencyProperty CategoryButtonStyleProperty =
        DependencyProperty.Register(nameof(CategoryButtonStyle), typeof(Style), typeof(EmojiPicker));

    public Style? CategoryButtonStyle
    {
        get => (Style?)GetValue(CategoryButtonStyleProperty);
        set => SetValue(CategoryButtonStyleProperty, value);
    }

    public static readonly DependencyProperty PopupBorderStyleProperty =
        DependencyProperty.Register(nameof(PopupBorderStyle), typeof(Style), typeof(EmojiPicker));

    public Style? PopupBorderStyle
    {
        get => (Style?)GetValue(PopupBorderStyleProperty);
        set => SetValue(PopupBorderStyleProperty, value);
    }

    public static readonly DependencyProperty EmojiListStyleProperty =
        DependencyProperty.Register(nameof(EmojiListStyle), typeof(Style), typeof(EmojiPicker));

    public Style? EmojiListStyle
    {
        get => (Style?)GetValue(EmojiListStyleProperty);
        set => SetValue(EmojiListStyleProperty, value);
    }

    // ═══════════════════════════════════════════════════════════════════════════
    // Routed event
    // ═══════════════════════════════════════════════════════════════════════════

    public static readonly RoutedEvent SelectedEmojiChangedEvent =
        EventManager.RegisterRoutedEvent(
            nameof(SelectedEmojiChanged),
            RoutingStrategy.Bubble,
            typeof(RoutedPropertyChangedEventHandler<string?>),
            typeof(EmojiPicker));

    public event RoutedPropertyChangedEventHandler<string?> SelectedEmojiChanged
    {
        add    => AddHandler(SelectedEmojiChangedEvent, value);
        remove => RemoveHandler(SelectedEmojiChangedEvent, value);
    }

    // ═══════════════════════════════════════════════════════════════════════════
    // DP callbacks
    // ═══════════════════════════════════════════════════════════════════════════

    private static void OnSelectedEmojiChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var picker = (EmojiPicker)d;
        picker.RaiseEvent(new RoutedPropertyChangedEventArgs<string?>(
            (string?)e.OldValue, (string?)e.NewValue, SelectedEmojiChangedEvent));
    }

    private static void OnIsOpenChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var picker = (EmojiPicker)d;
        bool open = (bool)e.NewValue;
        if (picker._popup is not null)
            picker._popup.IsOpen = open;
        if (open)
            picker._searchBox?.Focus();
    }

    private static void OnSelectedCategoryChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var picker = (EmojiPicker)d;
        if (e.NewValue is EmojiCategory)
        {
            // Switching to a category clears the active search
            picker._searchText = "";
            picker._searchBox?.Clear(); // triggers TextChanged → _searchText="" (no loop, text is already "")
        }
        picker.RefreshDisplayedEmojis();
    }

    // ═══════════════════════════════════════════════════════════════════════════
    // Template
    // ═══════════════════════════════════════════════════════════════════════════

    public override void OnApplyTemplate()
    {
        // Unsubscribe from any previous template parts (supports re-templating at runtime)
        if (_searchBox is not null) _searchBox.TextChanged -= OnSearchTextChanged;
        if (_emojiList is not null) _emojiList.SelectionChanged -= OnEmojiSelected;
        if (_popup     is not null) _popup.Closed -= OnPopupClosed;

        base.OnApplyTemplate();

        _toggle    = GetTemplateChild("PART_Toggle")    as ToggleButton;
        _popup     = GetTemplateChild("PART_Popup")     as Popup;
        _searchBox = GetTemplateChild("PART_SearchBox") as TextBox;
        _emojiList = GetTemplateChild("PART_EmojiList") as ListBox;

        if (_emojiList is not null)
            _emojiList.ItemsSource = _displayedEmojis;

        if (_searchBox is not null)
            _searchBox.TextChanged += OnSearchTextChanged;

        if (_emojiList is not null)
            _emojiList.SelectionChanged += OnEmojiSelected;

        if (_popup is not null)
            _popup.Closed += OnPopupClosed;

        RefreshDisplayedEmojis();
    }

    // ═══════════════════════════════════════════════════════════════════════════
    // Keyboard navigation — prepared for v2 (empty stub prevents breaking changes)
    // ═══════════════════════════════════════════════════════════════════════════

    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        base.OnPreviewKeyDown(e);
        // v2: Esc closes popup, Enter confirms selection, arrows navigate grid, Tab switches tabs
    }

    // ═══════════════════════════════════════════════════════════════════════════
    // Private helpers
    // ═══════════════════════════════════════════════════════════════════════════

    private void RefreshDisplayedEmojis()
    {
        _displayedEmojis.Clear();
        IReadOnlyList<EmojiItem> source;
        if (string.IsNullOrEmpty(_searchText))
        {
            var cat = SelectedCategory ?? EmojiCategory.SmileysAndEmotion;
            source = EmojiService.ByCategory.TryGetValue(cat, out var list) ? list : [];
        }
        else
        {
            source = EmojiService.Search(_searchText);
        }
        foreach (var item in source)
            _displayedEmojis.Add(item);
    }

    private void OnSearchTextChanged(object sender, TextChangedEventArgs e)
    {
        _searchText = _searchBox!.Text;
        if (!string.IsNullOrEmpty(_searchText))
            SetCurrentValue(SelectedCategoryProperty, null); // null = search mode active
        RefreshDisplayedEmojis();
    }

    private void OnEmojiSelected(object sender, SelectionChangedEventArgs e)
    {
        if (_emojiList!.SelectedItem is EmojiItem item)
        {
            SetCurrentValue(SelectedEmojiProperty, item.Value);
            SetCurrentValue(IsOpenProperty, false);
            _emojiList.SelectedItem = null; // reset so same emoji can be picked again
        }
    }

    private void OnPopupClosed(object? sender, EventArgs e)
        => SetCurrentValue(IsOpenProperty, false);
}
