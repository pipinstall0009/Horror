namespace Horror.UI.Menu;

using System;
using System.Collections.Generic;
using Godot;
using Horror.Logic.Menu;
using Horror.Logic.Narrative;

public partial class NewStoryContent : VBoxContainer
{
  private IReadOnlyList<NarrativeProfile> _profilesData = [];
  private MenuSettings _settings = null!;
  private VBoxContainer _welcome = null!;
  private ScrollContainer _setupScroll = null!;
  private Button _welcomeNext = null!;
  private OptionButton _profiles = null!;
  private Label _profileDescription = null!, _profileQuote = null!;
  private TextureRect _profileIcon = null!;
  private readonly OptionButton _guidance = new();
  private readonly CheckButton _timers = new() { Text = "Ответы без таймера" };
  private readonly CheckButton _instant = new() { Text = "Показывать реплики сразу" };
  private readonly CheckButton _language = new() { Text = "Смягчить лексику" };

  public event Action<string>? StartRequested;
  public event Action? BackRequested;
  public event Action? SettingsChanged;
  public event Action<bool>? LanguageChanged;
  public event Action? HoverRequested;

  public void Setup(IReadOnlyList<NarrativeProfile> profiles, MenuSettings settings)
  {
    _profilesData = profiles;
    _settings = settings;
    SizeFlagsVertical = SizeFlags.ExpandFill;
    _welcome = new VBoxContainer { SizeFlagsVertical = SizeFlags.ExpandFill };
    _welcome.AddThemeConstantOverride("separation", 12);
    AddChild(_welcome);
    var dedication = MenuPresentation.Text("ОБРАЩЕНИЕ К ИГРОКУ", MenuPresentation.Eyebrow);
    _welcome.AddChild(dedication);
    _welcome.AddChild(new HSeparator());
    var welcomeScroll = new ScrollContainer { SizeFlagsVertical = SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
    var welcomeText = new Label
    {
      Text = """
        У каждой истории есть герой. У этой героя два.

        Один из них — персонаж, чью жизнь вам предстоит прожить. Второй — вы сами.

        Мы создали эту игру как возможность заглянуть в себя. В привычных разговорах, трудных решениях и мгновениях страха вы можете заметить в себе то, о чём прежде редко задумывались.

        Когда придёт время выбирать, прислушайтесь к своему искреннему ответу. Кого вы готовы защитить? О чём промолчите? Сможете ли признаться в собственном страхе? Что сделаете, когда никто не увидит вашего поступка?

        Возможно, вы обнаружите в себе неожиданную смелость. Возможно, узнаете, как сильно вам хочется быть понятым, услышанным или принятым. У каждого человека есть свои уязвимости, надежды и способы справляться со страхом.

        Позвольте себе ошибаться, сомневаться и чувствовать.

        В конце этой истории вы поймёте, почему для нас так важен каждый ваш выбор. И, возможно, взглянете на некоторые свои решения совсем иначе.

        Спасибо, что доверили этой истории немного себя.
        """,
      AutowrapMode = TextServer.AutowrapMode.WordSmart,
      SizeFlagsHorizontal = SizeFlags.ExpandFill
    };
    welcomeText.AddThemeFontSizeOverride("font_size", 19);
    welcomeScroll.AddChild(welcomeText);
    _welcome.AddChild(welcomeScroll);
    var welcomeActions = new HBoxContainer();
    _welcomeNext = new Button { Text = "Начать путешествие", ThemeTypeVariation = MenuPresentation.Primary, SizeFlagsHorizontal = SizeFlags.ExpandFill };
    _welcomeNext.Pressed += ShowSetup;
    var welcomeBack = new Button { Text = "Назад" };
    welcomeBack.Pressed += () => BackRequested?.Invoke();
    welcomeActions.AddChild(_welcomeNext);
    welcomeActions.AddChild(welcomeBack);
    var invitation = MenuPresentation.Text("Будьте предельно честны с собой.", MenuPresentation.Heading);
    _welcome.AddChild(invitation);
    _welcome.AddChild(welcomeActions);
    _setupScroll = new ScrollContainer { SizeFlagsVertical = SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
    var setupBox = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
    _setupScroll.AddChild(setupBox);
    AddChild(_setupScroll);
    BuildSetup(setupBox);

  }

  private void BuildSetup(VBoxContainer v)
  {
    v.AddThemeConstantOverride("separation", 10);
    v.AddChild(MenuPresentation.Text("На кого вы больше похожи?", MenuPresentation.Heading));
    _profiles = new OptionButton();
    foreach (var profile in _profilesData)
    {
      _profiles.AddIconItem(ProfileIcon(profile), profile.Name);
    }
    _profiles.Select(-1);
    v.AddChild(_profiles);
    var header = new HBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
    _profileIcon = new TextureRect
    {
      CustomMinimumSize = new Vector2(64, 64),
      ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
      StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
      Visible = false
    };
    _profileQuote = new Label
    {
      AutowrapMode = TextServer.AutowrapMode.WordSmart,
      SizeFlagsHorizontal = SizeFlags.ExpandFill,
      SizeFlagsVertical = SizeFlags.ShrinkCenter
    };
    _profileQuote.AddThemeFontSizeOverride("font_size", 22);
    _profileQuote.AddThemeColorOverride("font_color", MenuTheme.Accent);
    header.AddChild(_profileIcon);
    header.AddChild(_profileQuote);
    v.AddChild(header);
    _profileDescription = new Label
    {
      Text = "Выберите описание, которое вам ближе всего.",
      AutowrapMode = TextServer.AutowrapMode.WordSmart,
      SizeFlagsHorizontal = SizeFlags.ExpandFill
    };
    v.AddChild(_profileDescription);
    _profiles.ItemSelected += index =>
    {
      var profile = _profilesData[(int)index];
      _profileDescription.Text = profile.Description;
      _profileQuote.Text = profile.Quote ?? "";
      _profileIcon.Texture = ProfileIcon(profile);
      _profileIcon.Show();
    };
    var row = new HBoxContainer();
    row.AddChild(new Label { Text = "Подсказки", SizeFlagsHorizontal = SizeFlags.ExpandFill });
    foreach (var label in SettingsPanel.GuidanceLabels)
    {
      _guidance.AddItem(label);
    }
    _guidance.ItemSelected += index => { _settings.Guidance = (GuidanceMode)index; SettingsChanged?.Invoke(); };
    row.AddChild(_guidance);
    v.AddChild(row);
    _instant.Toggled += value => { _settings.InstantText = value; SettingsChanged?.Invoke(); };
    _timers.Toggled += value => { _settings.RelaxedTimers = value; SettingsChanged?.Invoke(); };
    _language.Toggled += value => LanguageChanged?.Invoke(value);
    v.AddChild(_instant);
    v.AddChild(_timers);
    v.AddChild(_language);
    v.AddChild(new HSeparator());

    var bh = new HBoxContainer();
    var start = new Button
    {
      Text = "Войти в историю",
      SizeFlagsHorizontal = SizeFlags.ExpandFill,
      ThemeTypeVariation = MenuPresentation.Primary
    };
    start.Pressed += () =>
    {
      if (_profiles.Selected < 0)
      {
        _profiles.GrabFocus();
        return;
      }
      StartRequested?.Invoke(_profilesData[_profiles.Selected].Id);
    };
    start.MouseEntered += () => HoverRequested?.Invoke();
    var back = new Button { Text = "Назад" };
    back.Pressed += () => BackRequested?.Invoke();
    back.MouseEntered += () => HoverRequested?.Invoke();
    bh.AddChild(start);
    bh.AddChild(back);
    v.AddChild(bh);
  }

  private static Texture2D? ProfileIcon(NarrativeProfile profile)
    => profile.Icon is { Length: > 0 } icon ? GD.Load<Texture2D>($"res://assets/ui/profiles/{icon}.svg") : null;

  private void ShowSetup()
  {
    _welcome.Hide();
    _setupScroll.Show();
    _profiles.GrabFocus();
    HoverRequested?.Invoke();
  }

  public void ShowWelcome()
  {
    _profiles.Select(-1);
    _profileDescription.Text = "Выберите описание, которое вам ближе всего.";
    _profileQuote.Text = "";
    _profileIcon.Hide();
    _setupScroll.Hide();
    _welcome.Show();
    _welcomeNext.GrabFocus();
  }

  public void FocusProfile() => _profiles.GrabFocus();

  public void SyncSetupControls(bool softenLanguage)
  {
    _guidance.Select((int)_settings.Guidance);
    _instant.SetPressedNoSignal(_settings.InstantText);
    _timers.SetPressedNoSignal(_settings.RelaxedTimers);
    _language.SetPressedNoSignal(softenLanguage);
  }

}
