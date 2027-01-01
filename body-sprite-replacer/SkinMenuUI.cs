using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

internal static class SkinMenuUI
{
    private const float WindowWidth = 780f;
    private const float WindowHeight = 640f;

    private static GameObject _canvas;
    private static GraphicRaycaster _canvasRaycaster;
    private static readonly HashSet<GraphicRaycaster> _disabledRaycasters = new HashSet<GraphicRaycaster>();
    private static readonly HashSet<Behaviour> _disabledButtons = new HashSet<Behaviour>();
    private static Type _adaptiveButtonType;
    private static GameObject _popupWindow;
    private static GameObject _popupBackdrop;
    private static GameObject _grid;
    private static GameObject _browserWindow;
    private static GameObject _browserBackdrop;
    private static TMP_InputField _pathInput;
    private static RectTransform _listContent;
    private static ScrollRect _listScroll;
    private static TextMeshProUGUI _statusText;
    private static ScrollRect _statusScroll;
    private static string _browserPath;
    private static string _pendingSlot;
    private static bool _visible;
    private static Sprite _placeholder;

    // Every preview fits in this box, so a wide head does not fill the card.
    private const float PreviewWidth = 120f;
    private const float PreviewHeight = 84f;

    private static readonly Dictionary<string, Image> _cardBackgrounds = new Dictionary<string, Image>();
    private static readonly Dictionary<string, Outline> _cardOutlines = new Dictionary<string, Outline>();
    private static readonly Dictionary<string, Button> _cardSelectButtons = new Dictionary<string, Button>();
    private static readonly Dictionary<string, Button> _cardSwitchButtons = new Dictionary<string, Button>();
    private static readonly Dictionary<string, Button> _cardScaleButtons = new Dictionary<string, Button>();
    private static readonly Dictionary<string, TextMeshProUGUI> _cardScaleLabels = new Dictionary<string, TextMeshProUGUI>();
    private static readonly Button[] _speciesButtons = new Button[3];
    private static readonly string[] _speciesLabels = { "Expie", "Milky", "Dune" };
    private static int _browseSpecies;
    private static Button _defaultButton;
    private static TextMeshProUGUI _hint;
    private static readonly List<Texture2D> _previewTextures = new List<Texture2D>();
    private static Button _lockButton;
    private static TextMeshProUGUI _lockStatus;
    private static TextMeshProUGUI _rateLimitLabel;
    private static Button _shareButton;
    private static Button _downloadButton;
    private static Button _cacheButton;
    private static bool _openOnShow;
    private static bool _cooldownShown;
    private static GameObject _scaleWindow;
    private static GameObject _scaleBackdrop;
    private static TMP_InputField _scaleXInput;
    private static TMP_InputField _scaleYInput;
    private static Button _hitboxToggle;
    private static TextMeshProUGUI _scaleStatus;
    private static string _scaleSlot;
    private static bool _scaleHitbox;

    internal static bool IsFolderBrowserOpen => _browserWindow != null;

    internal static bool IsScaleEditorOpen => _scaleWindow != null;

    internal static bool IsPopupOpen => _popupWindow != null && _popupWindow.activeSelf;

    internal static void EnsureCanvas()
    {
        if (_canvas != null) return;

        GameTheme.Resolve();
        _placeholder = SpriteReplacerPlugin.LoadEmbeddedSprite("body_sprite_replacer.resources.spritereplacer1.png");

        GameObject canvasObj = new GameObject("SpriteReplacerMenuCanvas");
        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 9999;

        CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = GameTheme.ReferenceResolution;
        scaler.matchWidthOrHeight = GameTheme.MatchWidthOrHeight;

        _canvasRaycaster = canvasObj.AddComponent<GraphicRaycaster>();
        UnityEngine.Object.DontDestroyOnLoad(canvasObj);
        _canvas = canvasObj;

        CreateTopButton(canvasObj.transform);
    }

    internal static void SetVisible(bool visible)
    {
        if (_canvas == null) return;
        if (_visible == visible && _canvas.activeSelf == visible) return;

        _visible = visible;

        if (!visible)
        {
            CloseFolderBrowser();
            CloseScaleEditor();
            ClosePopup();
        }

        _canvas.SetActive(visible);

        if (visible && (_openOnShow || SkinLock.CanChangeOnce))
        {
            _openOnShow = false;
            OpenPopup();
        }
    }

    internal static void RefreshSelection()
    {
        bool live = _browseSpecies == SpriteReplacerPlugin.ActiveSpecies;
        string marked = live
            ? SpriteReplacerPlugin.ActiveSlot
            : SpriteReplacerPlugin.FolderForSpecies(_browseSpecies);

        foreach (var pair in _cardBackgrounds)
        {
            bool active = pair.Key == marked;

            if (pair.Value != null)
                pair.Value.color = active ? GameTheme.ActiveCardColor : GameTheme.CardColor;

            if (_cardOutlines.TryGetValue(pair.Key, out Outline outline) && outline != null)
                outline.effectColor = active ? GameTheme.AccentColor : GameTheme.BorderColor;
        }

        RefreshSpeciesTabs();
        RefreshDefaultButton(marked);
    }

    private static void RefreshDefaultButton(string marked)
    {
        if (_defaultButton == null) return;

        TMP_Text label = _defaultButton.GetComponentInChildren<TMP_Text>();
        if (label == null) return;

        label.color = SlotFolders.IsDefault(marked) ? GameTheme.AccentColor : GameTheme.TextColor;
    }

    private static void ShowSpecies(int species)
    {
        if (species < 0 || species > 2) species = 0;

        _browseSpecies = species;
        RefreshSpeciesTabs();
        BuildGrid();
    }

    private static void RefreshSpeciesTabs()
    {
        for (int i = 0; i < _speciesButtons.Length; i++)
        {
            Button button = _speciesButtons[i];
            if (button == null) continue;

            TMP_Text label = button.GetComponentInChildren<TMP_Text>();
            if (label != null)
                label.color = i == _browseSpecies ? GameTheme.AccentColor : GameTheme.TextColor;
        }
    }

    // A slot on the live species page applies at once. A slot on another
    // page is only remembered for that species.
    private static void SelectBrowsedSlot(string slot)
    {
        if (_browseSpecies == SpriteReplacerPlugin.ActiveSpecies)
        {
            SpriteReplacerPlugin.SwitchToSlot(slot);
            return;
        }

        if (!SkinLock.CanChangeLocal) return;

        SpriteReplacerPlugin.RememberSpeciesSlot(_browseSpecies, slot);
        RefreshSelection();
    }

    private static void SelectDefaultSlot()
    {
        SelectBrowsedSlot(SlotFolders.DefaultFolder);
    }

    internal static void RefreshLockUi()
    {
        bool active = MpBody.IsActive;
        bool host = active && MpBody.IsHost;

        if (_lockButton != null)
        {
            _lockButton.gameObject.SetActive(host);
            TMP_Text label = _lockButton.GetComponentInChildren<TMP_Text>();
            if (label != null)
                label.text = SkinLock.IsLocked ? "Release lock" : "Lock skins";
        }

        if (_lockStatus != null)
        {
            if (MpSkinSync.IsCoolingDown)
            {
                _lockStatus.gameObject.SetActive(true);
                _lockStatus.text = "Skin change paused: " + MpSkinSync.CooldownSeconds + "s";
                _lockStatus.color = GameTheme.DangerColor;
                _cooldownShown = true;
            }
            else
            {
                _cooldownShown = false;
                _lockStatus.gameObject.SetActive(active && !host);

                if (SkinLock.CanChangeOnce)
                {
                    _lockStatus.text = "Locked. Choose one skin.";
                    _lockStatus.color = GameTheme.WarningColor;
                }
                else
                {
                    _lockStatus.text = SkinLock.IsLocked ? "Skins locked by host" : "Skins unlocked";
                    _lockStatus.color = SkinLock.IsLocked ? GameTheme.WarningColor : GameTheme.MutedColor;
                }
            }
        }

        bool canChange = SkinLock.CanChangeLocal;

        if (_defaultButton != null)
            _defaultButton.interactable = canChange;

        foreach (var pair in _cardSwitchButtons)
        {
            if (pair.Value != null)
                pair.Value.interactable = canChange;
        }

        foreach (var pair in _cardSelectButtons)
        {
            if (pair.Value != null)
                pair.Value.interactable = canChange
                    && SpriteReplacerPlugin.CharacterFolderExists(pair.Key, _browseSpecies);
        }

        foreach (var pair in _cardScaleButtons)
        {
            if (pair.Value != null)
                pair.Value.interactable = canChange;
        }

        UpdateCooldownLabel();
    }

    private static void UpdateCooldownLabel()
    {
        if (_rateLimitLabel == null) return;

        if (!MpSkinSync.IsCoolingDown)
        {
            if (_rateLimitLabel.gameObject.activeSelf)
                _rateLimitLabel.gameObject.SetActive(false);
            return;
        }

        if (!_rateLimitLabel.gameObject.activeSelf)
            _rateLimitLabel.gameObject.SetActive(true);

        string text = "Skin change paused: " + MpSkinSync.CooldownSeconds + "s";
        if (_rateLimitLabel.text != text)
            _rateLimitLabel.text = text;
    }

    private static void RefreshSettingsUi()
    {
        SetToggleLabel(_shareButton, "Share", SpriteReplacerPlugin.ShareSkins);
        SetToggleLabel(_downloadButton, "Download", SpriteReplacerPlugin.DownloadSkins);
    }

    private static void SetToggleLabel(Button button, string name, bool value)
    {
        if (button == null) return;

        TMP_Text label = button.GetComponentInChildren<TMP_Text>();
        if (label == null) return;

        label.text = name + ": " + (value ? "ON" : "OFF");
        label.color = value ? GameTheme.SuccessColor : GameTheme.MutedColor;
    }

    private static void ToggleShare()
    {
        SpriteReplacerPlugin.SetShareSkins(!SpriteReplacerPlugin.ShareSkins);
        MpSkinSync.OnShareChanged();
        RefreshSettingsUi();
    }

    private static void ToggleDownload()
    {
        SpriteReplacerPlugin.SetDownloadSkins(!SpriteReplacerPlugin.DownloadSkins);
        MpSkinSync.OnDownloadChanged();
        RefreshSettingsUi();
    }

    private static void ClearCache()
    {
        int count = MpSkinSync.ClearCache();
        SkinLock.AnnounceCacheCleared(count);
    }

    internal static void TickCooldown()
    {
        if (IsPopupOpen)
        {
            SetGameRaycasters(false);
            SetGameButtons(false);
        }

        UpdateCooldownLabel();

        if (!MpSkinSync.IsCoolingDown)
        {
            if (_cooldownShown)
            {
                _cooldownShown = false;
                RefreshLockUi();
            }
            return;
        }

        if (_lockStatus == null) return;

        string text = "Skin change paused: " + MpSkinSync.CooldownSeconds + "s";
        if (_lockStatus.text != text)
        {
            _lockStatus.text = text;
            _lockStatus.color = GameTheme.DangerColor;
        }
        _cooldownShown = true;
    }

    private static void CreateTopButton(Transform parent)
    {
        GameObject buttonObj = new GameObject("MenuButton");
        buttonObj.transform.SetParent(parent, false);

        RectTransform rect = buttonObj.AddComponent<RectTransform>();
        SetRect(rect, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(20f, -20f), new Vector2(64f, 64f));

        Image image = buttonObj.AddComponent<Image>();
        image.sprite = _placeholder;
        image.preserveAspect = true;

        Button button = buttonObj.AddComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(TogglePopup);

        _rateLimitLabel = CreateText(parent, "RateLimit", "", 16, GameTheme.DangerColor,
            TextAlignmentOptions.TopLeft);
        SetRect(_rateLimitLabel.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(0f, 1f), new Vector2(20f, -88f), new Vector2(260f, 24f));
        _rateLimitLabel.gameObject.SetActive(false);
    }

    private static void TogglePopup()
    {
        if (_popupWindow == null)
        {
            CreatePopup();
            SetPopupVisible(true);
        }
        else
        {
            SetPopupVisible(!_popupWindow.activeSelf);
        }

        RefreshLockUi();
    }

    internal static void OpenPopup()
    {
        if (_canvas == null) return;

        if (_popupWindow == null)
        {
            CreatePopup();
            SetPopupVisible(true);
            return;
        }

        SetPopupVisible(true);
        RefreshLockUi();
    }

    internal static void OpenPopupForChoice()
    {
        if (_canvas == null) return;

        if (!_canvas.activeInHierarchy)
        {
            _openOnShow = true;
            return;
        }

        OpenPopup();
    }

    private static void CreatePopup()
    {
        if (_canvas == null) return;

        CreateBackdrop();

        GameObject window = new GameObject("SkinReplacerPopup");
        window.transform.SetParent(_canvas.transform, false);

        RectTransform rect = window.AddComponent<RectTransform>();
        SetRect(rect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            Vector2.zero, new Vector2(WindowWidth, WindowHeight));

        Image background = window.AddComponent<Image>();
        GameTheme.StylePanel(background);

        GameObject bar = new GameObject("HeaderBar");
        bar.transform.SetParent(window.transform, false);
        RectTransform barRect = bar.AddComponent<RectTransform>();
        SetRect(barRect, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
            Vector2.zero, new Vector2(0f, 60f));
        bar.AddComponent<Image>().color = GameTheme.HeaderColor;

        TextMeshProUGUI title = CreateText(bar.transform, "Title", "Skin Replacer", 30,
            GameTheme.TextColor, TextAlignmentOptions.MidlineLeft);
        SetRect(title.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f),
            new Vector2(24f, 0f), new Vector2(360f, 0f));

        Button close = CreateButton(bar.transform, "Close", "X", GameTheme.DangerColor, 20);
        SetRect(close.GetComponent<RectTransform>(), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
            new Vector2(-14f, 0f), new Vector2(40f, 40f));
        close.onClick.AddListener(ClosePopup);

        _lockButton = CreateButton(bar.transform, "Lock", "Lock skins", GameTheme.WarningColor, 18);
        SetRect(_lockButton.GetComponent<RectTransform>(), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
            new Vector2(1f, 0.5f), new Vector2(-70f, 0f), new Vector2(170f, 32f));
        _lockButton.onClick.AddListener(SkinLock.Toggle);

        _lockStatus = CreateText(bar.transform, "LockStatus", "", 18, GameTheme.WarningColor,
            TextAlignmentOptions.MidlineRight);
        SetRect(_lockStatus.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
            new Vector2(1f, 0.5f), new Vector2(-70f, 0f), new Vector2(300f, 32f));

        _hint = CreateText(window.transform, "Hint",
            "Numpad 0 = default, 1-9 = slots.",
            14, GameTheme.MutedColor, TextAlignmentOptions.MidlineLeft);
        _hint.enableWordWrapping = false;
        SetRect(_hint.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(24f, -64f), new Vector2(330f, 28f));

        _shareButton = CreateButton(window.transform, "Share", "Share: ON",
            GameTheme.SuccessColor, 14);
        SetRect(_shareButton.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(0f, 1f), new Vector2(360f, -64f), new Vector2(120f, 28f));
        _shareButton.onClick.AddListener(ToggleShare);

        _downloadButton = CreateButton(window.transform, "Download", "Download: ON",
            GameTheme.SuccessColor, 14);
        SetRect(_downloadButton.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(0f, 1f), new Vector2(488f, -64f), new Vector2(150f, 28f));
        _downloadButton.onClick.AddListener(ToggleDownload);

        _cacheButton = CreateButton(window.transform, "Cache", "Clear cache",
            GameTheme.MutedColor, 14);
        SetRect(_cacheButton.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(0f, 1f), new Vector2(646f, -64f), new Vector2(110f, 28f));
        _cacheButton.onClick.AddListener(ClearCache);

        // Species tabs own the page below them. Each page has its own slots.
        for (int s = 0; s < _speciesLabels.Length; s++)
        {
            int species = s;
            Button tab = CreateButton(window.transform, "Species" + s, _speciesLabels[s],
                GameTheme.TextColor, 14);
            SetRect(tab.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(0f, 1f), new Vector2(24f + s * 148f, -100f), new Vector2(140f, 28f));
            tab.onClick.AddListener(() => ShowSpecies(species));
            _speciesButtons[s] = tab;
        }

        // default is one button, so the nine slots keep a 3 by 3 grid.
        _defaultButton = CreateButton(window.transform, "Default", "Default (0)",
            GameTheme.TextColor, 14);
        SetRect(_defaultButton.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f),
            new Vector2(1f, 1f), new Vector2(-24f, -100f), new Vector2(140f, 28f));
        _defaultButton.onClick.AddListener(SelectDefaultSlot);

        _browseSpecies = SpriteReplacerPlugin.ActiveSpecies;
        RefreshSpeciesTabs();

        _popupWindow = window;
        BuildGrid();
        RefreshLockUi();
        RefreshSettingsUi();
    }

    private static void BuildGrid()
    {
        if (_popupWindow == null) return;

        if (_grid != null)
        {
            _grid.SetActive(false);
            UnityEngine.Object.Destroy(_grid);
        }

        ClearPreviewTextures();
        _cardBackgrounds.Clear();
        _cardOutlines.Clear();
        _cardSelectButtons.Clear();
        _cardSwitchButtons.Clear();
        _cardScaleButtons.Clear();
        _cardScaleLabels.Clear();

        GameObject gridObj = new GameObject("CharacterGrid");
        gridObj.transform.SetParent(_popupWindow.transform, false);

        RectTransform gridRect = gridObj.AddComponent<RectTransform>();
        SetRect(gridRect, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(0f, -136f), new Vector2(740f, 464f));
        _grid = gridObj;

        const int columns = 3;
        const float cellWidth = 236f;
        // slots 1-9 only. The default button sits on the tab row.
        const float cellHeight = 148f;
        const float gap = 10f;
        float startX = -(columns * cellWidth + (columns - 1) * gap) / 2f + cellWidth / 2f;

        for (int i = 1; i <= SpriteReplacerPlugin.SlotCount; i++)
        {
            int index = i - 1;
            int row = index / columns;
            int column = index % columns;
            float x = startX + column * (cellWidth + gap);
            float y = -(row * (cellHeight + gap) + cellHeight / 2f);
            CreateCard(gridObj.transform, SlotFolders.SlotId(i), x, y, cellWidth, cellHeight);
        }

        RefreshSelection();
        RefreshLockUi();
    }

    private static void CreateCard(Transform parent, string slot, float x, float y, float width, float height)
    {
        bool hasSkin = SpriteReplacerPlugin.CharacterFolderExists(slot, _browseSpecies);

        GameObject card = new GameObject("Card_" + slot);
        card.transform.SetParent(parent, false);

        RectTransform rect = card.AddComponent<RectTransform>();
        SetRect(rect, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f),
            new Vector2(x, y), new Vector2(width, height));

        bool live = _browseSpecies == SpriteReplacerPlugin.ActiveSpecies;
        string marked = live
            ? SpriteReplacerPlugin.ActiveSlot
            : SpriteReplacerPlugin.FolderForSpecies(_browseSpecies);
        bool active = slot == marked;

        Image background = card.AddComponent<Image>();
        background.color = active ? GameTheme.ActiveCardColor : GameTheme.CardColor;
        _cardBackgrounds[slot] = background;

        Outline outline = card.AddComponent<Outline>();
        outline.effectColor = active ? GameTheme.AccentColor : GameTheme.BorderColor;
        outline.effectDistance = new Vector2(1.5f, -1.5f);
        outline.useGraphicAlpha = false;
        _cardOutlines[slot] = outline;

        GameObject previewObj = new GameObject("Preview");
        previewObj.transform.SetParent(card.transform, false);
        RectTransform previewRect = previewObj.AddComponent<RectTransform>();
        SetRect(previewRect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0f, 14f), new Vector2(PreviewWidth, PreviewHeight));

        Image preview = previewObj.AddComponent<Image>();
        Sprite headSprite = LoadHeadPreview(slot, out Sprite eyeSprite);
        preview.sprite = headSprite;
        preview.preserveAspect = true;
        preview.color = hasSkin ? Color.white : new Color(1f, 1f, 1f, 0.35f);

        // The game draws the eye on its own renderer above the head layer.
        // The preview must draw both, or a stock head looks eyeless.
        CreatePreviewEye(previewObj.transform, headSprite, eyeSprite, preview.color);

        // The slot number sits in the top-left corner. There is no text under
        // the preview.
        GameObject numberObj = new GameObject("SlotNumber");
        numberObj.transform.SetParent(card.transform, false);
        RectTransform numberRect = numberObj.AddComponent<RectTransform>();
        SetRect(numberRect, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(6f, -6f), new Vector2(30f, 26f));

        Image numberBackground = numberObj.AddComponent<Image>();
        numberBackground.color = GameTheme.HeaderColor;

        Outline numberOutline = numberObj.AddComponent<Outline>();
        numberOutline.effectColor = GameTheme.BorderColor;
        numberOutline.effectDistance = new Vector2(1f, -1f);
        numberOutline.useGraphicAlpha = false;

        TextMeshProUGUI numberLabel = CreateText(numberObj.transform, "Number",
            (SlotFolders.Index(slot) + 1).ToString(), 16,
            hasSkin ? GameTheme.TextColor : GameTheme.MutedColor, TextAlignmentOptions.Center);
        SetRect(numberLabel.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
            Vector2.zero, Vector2.zero);

        Button select = CreateButton(card.transform, "Select", "Select", GameTheme.TextColor, 16);
        SetRect(select.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
            new Vector2(-56f, 8f), new Vector2(104f, 28f));
        select.interactable = hasSkin && SkinLock.CanChangeLocal;
        select.onClick.AddListener(() => SelectBrowsedSlot(slot));
        _cardSelectButtons[slot] = select;

        Button switchButton = CreateButton(card.transform, "Switch", "Switch", GameTheme.SuccessColor, 16);
        SetRect(switchButton.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
            new Vector2(56f, 8f), new Vector2(104f, 28f));
        switchButton.interactable = SkinLock.CanChangeLocal;
        switchButton.onClick.AddListener(() => OpenFolderBrowser(slot));
        _cardSwitchButtons[slot] = switchButton;

        // Top-right corner: per-slot scale editor and the current scale.
        Button scaleButton = CreateButton(card.transform, "Scale", "Scale", GameTheme.AccentColor, 12);
        SetRect(scaleButton.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
            new Vector2(-6f, -6f), new Vector2(56f, 22f));
        scaleButton.interactable = SkinLock.CanChangeLocal;
        scaleButton.onClick.AddListener(() => OpenScaleEditor(slot));
        _cardScaleButtons[slot] = scaleButton;

        TextMeshProUGUI scaleLabel = CreateText(card.transform, "ScaleLabel", ScaleLabel(slot), 10,
            GameTheme.MutedColor, TextAlignmentOptions.TopRight);
        scaleLabel.enableWordWrapping = false;
        SetRect(scaleLabel.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
            new Vector2(-6f, -32f), new Vector2(120f, 16f));
        _cardScaleLabels[slot] = scaleLabel;
    }

    private static string ScaleLabel(string slot)
    {
        string path = Path.Combine(SpriteReplacerPlugin.SlotDirectory(slot, _browseSpecies),
            SkinScaleSettings.FileName);
        SkinScaleSettings scale = SkinScaleSettings.LoadFromFile(path, null);
        if (scale.IsDefault) return string.Empty;

        string text = scale.ScaleX.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture)
            + "x" + scale.ScaleY.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
        if (scale.Hitbox) text += " +hitbox";
        return text;
    }

    // The game draws the body head on two layers: a head sprite and an eye
    // sprite. The stock Exp head is an eyeless 26 by 12 layer, so a preview
    // that shows only the head has no face. Load the eye layer too.
    private static Sprite LoadHeadPreview(string slot, out Sprite eyeSprite)
    {
        eyeSprite = null;

        string root = SpriteReplacerPlugin.SlotDirectory(slot, _browseSpecies);
        string path = FindPreviewFile(root, HeadPreviewNames(_browseSpecies));
        if (path == null)
        {
            string headDir = Path.Combine(root, "Head");
            if (Directory.Exists(headDir))
            {
                string[] pngs = Directory.GetFiles(headDir, "*.png");
                if (pngs.Length > 0) path = pngs[0];
            }
        }

        if (path == null) return _placeholder;

        Sprite head = LoadPreviewSprite(path, slot + "_preview");
        if (head == null) return _placeholder;

        if (IsLayeredHead(path))
        {
            string eyePath = FindPreviewFile(root, EyePreviewNames(_browseSpecies));
            if (eyePath != null) eyeSprite = LoadPreviewSprite(eyePath, slot + "_preview_eye");
        }

        return head;
    }

    private static string[] HeadPreviewNames(int species)
    {
        if (species == 1)
        {
            return new[]
            {
                "milkyheadback",
                "milkyheadbackmouthopen",
                "milkyheadbackmouthhalfopen",
                "experimentHead",
                "experimentHeadBack"
            };
        }

        if (species == 2)
        {
            return new[]
            {
                "duneHeadBack",
                "duneHeadMouth",
                "duneHeadMouthHalf",
                "experimentHead",
                "experimentHeadBack"
            };
        }

        return new[]
        {
            "experimentHead",
            "experimentHeadBack",
            "experimentHeadBackMouth",
            "experimentHeadBackMouthMini"
        };
    }

    private static string[] EyePreviewNames(int species)
    {
        if (species == 1) return new[] { "milkyeyeopen", "experimentEyeOpen" };
        if (species == 2) return new[] { "duneEyes", "experimentEyeOpen" };
        return new[] { "experimentEyeOpen" };
    }

    private static string FindPreviewFile(string root, string[] names)
    {
        foreach (string name in names)
        {
            string candidate = Path.Combine(root, "Head", name + ".png");
            if (File.Exists(candidate)) return candidate;
        }

        return null;
    }

    // A head layer has no face of its own. The eye layer goes on top.
    private static bool IsLayeredHead(string path)
    {
        string name = Path.GetFileNameWithoutExtension(path);
        return name.IndexOf("headback", StringComparison.OrdinalIgnoreCase) >= 0 ||
               name.IndexOf("headmouth", StringComparison.OrdinalIgnoreCase) >= 0;
    }

    // The eye keeps the head's pixel scale, so the two layers line up.
    private static void CreatePreviewEye(Transform parent, Sprite head, Sprite eye, Color color)
    {
        if (head == null || eye == null) return;

        float headWidth = Mathf.Max(1f, head.texture.width);
        float headHeight = Mathf.Max(1f, head.texture.height);
        float unit = Mathf.Min(PreviewWidth / headWidth, PreviewHeight / headHeight);

        GameObject eyeObj = new GameObject("PreviewEye");
        eyeObj.transform.SetParent(parent, false);
        RectTransform eyeRect = eyeObj.AddComponent<RectTransform>();
        SetRect(eyeRect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            Vector2.zero, new Vector2(eye.texture.width * unit, eye.texture.height * unit));

        Image image = eyeObj.AddComponent<Image>();
        image.sprite = eye;
        image.preserveAspect = true;
        image.raycastTarget = false;
        image.color = color;
    }

    private static Sprite LoadPreviewSprite(string path, string name)
    {
        Texture2D texture = null;
        try
        {
            byte[] data = File.ReadAllBytes(path);
            texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            texture.filterMode = FilterMode.Point;

            if (ImageConversion.LoadImage(texture, data))
            {
                SkinScaleSettings scale = SkinScaleSettings.LoadFromFile(
                    Path.Combine(root, SkinScaleSettings.FileName), null);
                if (scale.HasSpriteScale)
                {
                    Texture2D scaled = SkinScaleApplier.ScaleTexture(texture, scale.ScaleX, scale.ScaleY);
                    if (!ReferenceEquals(scaled, texture))
                    {
                        UnityEngine.Object.Destroy(texture);
                        texture = scaled;
                    }
                }

                _previewTextures.Add(texture);
                Sprite sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height),
                    new Vector2(0.5f, 0.5f), 8f);
                sprite.name = name;
                return sprite;
            }

            UnityEngine.Object.Destroy(texture);
        }
        catch (Exception ex)
        {
            if (texture != null) UnityEngine.Object.Destroy(texture);
            SpriteReplacerPlugin.Log.LogWarning("Could not load preview " + path + ": " + ex.Message);
        }

        return null;
    }

    private static void ClearPreviewTextures()
    {
        foreach (Texture2D texture in _previewTextures)
        {
            if (texture != null) UnityEngine.Object.Destroy(texture);
        }
        _previewTextures.Clear();
    }

    private static void ClosePopup()
    {
        SetPopupVisible(false);
    }

    private static void SetPopupVisible(bool visible)
    {
        if (_popupWindow != null)
            _popupWindow.SetActive(visible);
        if (_popupBackdrop != null)
            _popupBackdrop.SetActive(visible);

        SetGameRaycasters(!visible);
        SetGameButtons(!visible);

        if (visible)
        {
            int live = SpriteReplacerPlugin.ActiveSpecies;
            if (_browseSpecies != live)
            {
                _browseSpecies = live;
                RefreshSpeciesTabs();
                BuildGrid();
            }
        }
    }

    private static void SetGameButtons(bool enabled)
    {
        if (enabled)
        {
            foreach (Behaviour button in _disabledButtons)
            {
                if (button != null) button.enabled = true;
            }
            _disabledButtons.Clear();
            return;
        }

        if (_adaptiveButtonType == null)
            _adaptiveButtonType = typeof(Limb).Assembly.GetType("AdaptiveButton", false);
        if (_adaptiveButtonType == null) return;

        foreach (UnityEngine.Object obj in UnityEngine.Object.FindObjectsOfType(_adaptiveButtonType))
        {
            if (!(obj is Behaviour button) || !button.enabled) continue;

            button.enabled = false;
            _disabledButtons.Add(button);
        }
    }

    private static void SetGameRaycasters(bool enabled)
    {
        if (enabled)
        {
            foreach (GraphicRaycaster raycaster in _disabledRaycasters)
            {
                if (raycaster != null) raycaster.enabled = true;
            }
            _disabledRaycasters.Clear();
            return;
        }

        foreach (GraphicRaycaster raycaster in UnityEngine.Object.FindObjectsOfType<GraphicRaycaster>())
        {
            if (raycaster == null || raycaster == _canvasRaycaster) continue;
            if (!raycaster.enabled) continue;

            raycaster.enabled = false;
            _disabledRaycasters.Add(raycaster);
        }
    }

    private static void CreateBackdrop()
    {
        if (_popupBackdrop != null) return;

        GameObject backdrop = new GameObject("SkinReplacerBackdrop");
        backdrop.transform.SetParent(_canvas.transform, false);
        RectTransform rect = backdrop.AddComponent<RectTransform>();
        SetRect(rect, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
            Vector2.zero, Vector2.zero);

        Image image = backdrop.AddComponent<Image>();
        image.color = new Color(0f, 0f, 0f, 0.35f);
        image.raycastTarget = true;

        Button button = backdrop.AddComponent<Button>();
        button.targetGraphic = image;
        button.transition = Selectable.Transition.None;
        button.onClick.AddListener(CloseFromBackdrop);

        backdrop.transform.SetAsFirstSibling();
        _popupBackdrop = backdrop;
    }

    private static void CloseFromBackdrop()
    {
        CloseFolderBrowser();
        CloseScaleEditor();
        SetPopupVisible(false);
    }

    private static void OpenFolderBrowser(string slot)
    {
        CloseFolderBrowser();
        _pendingSlot = slot;
        _browserPath = GetStartDirectory();
        CreateBrowserWindow();
        Navigate(_browserPath);
    }

    private static string GetStartDirectory()
    {
        string desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
        if (!string.IsNullOrEmpty(desktop) && Directory.Exists(desktop)) return desktop;
        return SpriteReplacerPlugin.SpritesPath;
    }

    private static void CreateBrowserWindow()
    {
        if (_canvas == null) return;

        GameObject backdrop = new GameObject("SkinBrowserBackdrop");
        backdrop.transform.SetParent(_canvas.transform, false);
        RectTransform backdropRect = backdrop.AddComponent<RectTransform>();
        SetRect(backdropRect, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        Image backdropImage = backdrop.AddComponent<Image>();
        backdropImage.color = new Color(0f, 0f, 0f, 0.7f);
        _browserBackdrop = backdrop;

        GameObject window = new GameObject("SkinBrowserWindow");
        window.transform.SetParent(_canvas.transform, false);
        RectTransform rect = window.AddComponent<RectTransform>();
        SetRect(rect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            Vector2.zero, new Vector2(760f, 560f));

        Image background = window.AddComponent<Image>();
        GameTheme.StylePanel(background);
        _browserWindow = window;

        GameObject bar = new GameObject("HeaderBar");
        bar.transform.SetParent(window.transform, false);
        RectTransform barRect = bar.AddComponent<RectTransform>();
        SetRect(barRect, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
            Vector2.zero, new Vector2(0f, 48f));
        bar.AddComponent<Image>().color = GameTheme.HeaderColor;

        TextMeshProUGUI header = CreateText(bar.transform, "Header",
            "Switch " + SpriteReplacerPlugin.SpeciesPageNames[_browseSpecies] + " / "
                + SlotFolders.DisplayName(_pendingSlot) + ": choose a skin folder",
            24, GameTheme.TextColor, TextAlignmentOptions.MidlineLeft);
        SetRect(header.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
            Vector2.zero, new Vector2(-48f, 0f));

        Button up = CreateButton(window.transform, "Up", "Up", GameTheme.TextColor, 16);
        SetRect(up.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(24f, -56f), new Vector2(56f, 32f));
        up.onClick.AddListener(NavigateUp);

        _pathInput = CreateInputField(window.transform, "PathInput");
        SetRect(_pathInput.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(88f, -56f), new Vector2(500f, 32f));
        _pathInput.onEndEdit.AddListener(Navigate);

        Button go = CreateButton(window.transform, "Go", "Go", GameTheme.TextColor, 16);
        SetRect(go.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(596f, -56f), new Vector2(60f, 32f));
        go.onClick.AddListener(() => Navigate(_pathInput.text));

        Button drives = CreateButton(window.transform, "Drives", "Drives", GameTheme.TextColor, 16);
        SetRect(drives.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(664f, -56f), new Vector2(72f, 32f));
        drives.onClick.AddListener(ShowDrives);

        GameObject statusBox = new GameObject("StatusBox");
        statusBox.transform.SetParent(window.transform, false);
        RectTransform statusBoxRect = statusBox.AddComponent<RectTransform>();
        SetRect(statusBoxRect, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(24f, -96f), new Vector2(712f, 100f));
        _statusScroll = statusBox.AddComponent<ScrollRect>();

        GameObject statusViewport = new GameObject("Viewport");
        statusViewport.transform.SetParent(statusBox.transform, false);
        RectTransform statusViewportRect = statusViewport.AddComponent<RectTransform>();
        SetRect(statusViewportRect, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
            Vector2.zero, Vector2.zero);
        statusViewport.AddComponent<RectMask2D>();
        Image statusViewportImage = statusViewport.AddComponent<Image>();
        statusViewportImage.color = new Color(0f, 0f, 0f, 0.01f);

        _statusText = CreateText(statusViewport.transform, "Status",
            "Choose the folder that contains Body and Head.",
            14, GameTheme.MutedColor, TextAlignmentOptions.TopLeft);
        _statusText.richText = false;
        _statusText.overflowMode = TextOverflowModes.Overflow;
        RectTransform statusTextRect = _statusText.rectTransform;
        statusTextRect.anchorMin = new Vector2(0f, 1f);
        statusTextRect.anchorMax = new Vector2(1f, 1f);
        statusTextRect.pivot = new Vector2(0.5f, 1f);
        statusTextRect.anchoredPosition = Vector2.zero;
        statusTextRect.sizeDelta = Vector2.zero;
        ContentSizeFitter statusFitter = _statusText.gameObject.AddComponent<ContentSizeFitter>();
        statusFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        _statusScroll.viewport = statusViewportRect;
        _statusScroll.content = statusTextRect;
        _statusScroll.horizontal = false;
        _statusScroll.vertical = true;
        _statusScroll.movementType = ScrollRect.MovementType.Clamped;
        _statusScroll.scrollSensitivity = 20f;

        GameObject list = new GameObject("FolderList");
        list.transform.SetParent(window.transform, false);
        RectTransform listRect = list.AddComponent<RectTransform>();
        SetRect(listRect, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(24f, -200f), new Vector2(712f, 296f));
        _listScroll = list.AddComponent<ScrollRect>();

        GameObject viewport = new GameObject("Viewport");
        viewport.transform.SetParent(list.transform, false);
        RectTransform viewportRect = viewport.AddComponent<RectTransform>();
        SetRect(viewportRect, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        viewport.AddComponent<RectMask2D>();
        Image viewportImage = viewport.AddComponent<Image>();
        viewportImage.color = new Color(0f, 0f, 0f, 0.01f);
        _listScroll.viewport = viewportRect;

        GameObject content = new GameObject("Content");
        content.transform.SetParent(viewport.transform, false);
        _listContent = content.AddComponent<RectTransform>();
        _listContent.anchorMin = new Vector2(0f, 1f);
        _listContent.anchorMax = new Vector2(1f, 1f);
        _listContent.pivot = new Vector2(0.5f, 1f);
        _listContent.anchoredPosition = Vector2.zero;
        _listContent.sizeDelta = Vector2.zero;

        VerticalLayoutGroup layout = content.AddComponent<VerticalLayoutGroup>();
        layout.spacing = 2f;
        layout.childControlHeight = true;
        layout.childControlWidth = true;
        layout.childForceExpandHeight = false;
        layout.childForceExpandWidth = true;

        ContentSizeFitter fitter = content.AddComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        _listScroll.content = _listContent;
        _listScroll.horizontal = false;
        _listScroll.vertical = true;
        _listScroll.movementType = ScrollRect.MovementType.Clamped;
        _listScroll.scrollSensitivity = 30f;

        Button use = CreateButton(window.transform, "Use", "Use this folder", GameTheme.SuccessColor, 16);
        SetRect(use.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(24f, -516f), new Vector2(220f, 32f));
        use.onClick.AddListener(UseSelectedFolder);

        Button close = CreateButton(window.transform, "Close", "Close", GameTheme.DangerColor, 16);
        SetRect(close.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
            new Vector2(-24f, -516f), new Vector2(96f, 32f));
        close.onClick.AddListener(CloseFolderBrowser);
    }

    private static TMP_InputField CreateInputField(Transform parent, string name)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        obj.AddComponent<RectTransform>();
        obj.SetActive(false);

        Image background = obj.AddComponent<Image>();
        background.color = GameTheme.InputColor;

        TMP_InputField field = obj.AddComponent<TMP_InputField>();
        field.targetGraphic = background;
        field.lineType = TMP_InputField.LineType.SingleLine;

        GameObject viewport = new GameObject("TextArea");
        viewport.transform.SetParent(obj.transform, false);
        RectTransform viewportRect = viewport.AddComponent<RectTransform>();
        SetRect(viewportRect, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
            new Vector2(8f, 0f), new Vector2(-16f, 0f));
        viewport.AddComponent<RectMask2D>();

        TextMeshProUGUI text = CreateText(viewport.transform, "Text", "", 16,
            GameTheme.TextColor, TextAlignmentOptions.MidlineLeft);
        SetRect(text.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
            Vector2.zero, Vector2.zero);
        text.enableWordWrapping = false;
        text.overflowMode = TextOverflowModes.Ellipsis;

        TextMeshProUGUI placeholder = CreateText(viewport.transform, "Placeholder", "Path", 16,
            GameTheme.MutedColor, TextAlignmentOptions.MidlineLeft);
        SetRect(placeholder.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
            Vector2.zero, Vector2.zero);
        placeholder.enableWordWrapping = false;

        field.textViewport = viewportRect;
        field.textComponent = text;
        field.placeholder = placeholder;
        field.caretWidth = 2;

        obj.SetActive(true);
        return field;
    }

    private static void NavigateUp()
    {
        if (string.IsNullOrEmpty(_browserPath))
        {
            ShowDrives();
            return;
        }

        DirectoryInfo parent = Directory.GetParent(_browserPath);
        if (parent == null)
        {
            ShowDrives();
            return;
        }

        Navigate(parent.FullName);
    }

    private static void ShowDrives()
    {
        ClearList();
        _browserPath = string.Empty;
        if (_pathInput != null) _pathInput.text = string.Empty;
        SetStatus("Select a drive.", GameTheme.MutedColor);

        DriveInfo[] drives;
        try
        {
            drives = DriveInfo.GetDrives();
        }
        catch (Exception ex)
        {
            SetStatus("Cannot list drives: " + ex.Message, GameTheme.DangerColor);
            return;
        }

        foreach (DriveInfo drive in drives)
        {
            if (!drive.IsReady) continue;
            AddFolderButton(drive.Name, drive.RootDirectory.FullName);
        }

        if (_listScroll != null) _listScroll.verticalNormalizedPosition = 1f;
    }

    private static void Navigate(string path)
    {
        if (string.IsNullOrWhiteSpace(path)) return;

        path = path.Trim().Trim('"');

        try
        {
            if (File.Exists(path)) path = Path.GetDirectoryName(path);
            path = Path.GetFullPath(path);
        }
        catch (Exception ex)
        {
            SetStatus("Invalid path: " + ex.Message, GameTheme.DangerColor);
            return;
        }

        if (!Directory.Exists(path))
        {
            SetStatus("Folder not found: " + path, GameTheme.DangerColor);
            return;
        }

        _browserPath = path;
        if (_pathInput != null) _pathInput.text = path;
        SetStatus("Open a subfolder, or use this folder.", GameTheme.MutedColor);
        PopulateList();
    }

    private static void PopulateList()
    {
        ClearList();

        string[] directories;
        try
        {
            directories = Directory.GetDirectories(_browserPath);
        }
        catch (Exception ex)
        {
            SetStatus("Cannot read this folder: " + ex.Message, GameTheme.DangerColor);
            return;
        }

        Array.Sort(directories, StringComparer.OrdinalIgnoreCase);

        int count = 0;
        foreach (string directory in directories)
        {
            if (count >= 300) break;

            string name = Path.GetFileName(directory);
            bool isSkin = Directory.Exists(Path.Combine(directory, "Body")) ||
                          Directory.Exists(Path.Combine(directory, "Head")) ||
                          Directory.Exists(Path.Combine(directory, "WoundView"));

            AddFolderButton(name + (isSkin ? "  [skin]" : string.Empty), directory);
            count++;
        }

        if (count == 0)
        {
            TextMeshProUGUI empty = CreateText(_listContent, "Empty", "No subfolders.", 16,
                GameTheme.MutedColor, TextAlignmentOptions.MidlineLeft);
            LayoutElement element = empty.gameObject.AddComponent<LayoutElement>();
            element.minHeight = 28f;
        }

        if (_listScroll != null) _listScroll.verticalNormalizedPosition = 1f;
    }

    private static void AddFolderButton(string label, string path)
    {
        Button button = CreateButton(_listContent, "Folder", label, GameTheme.TextColor, 16);

        LayoutElement element = button.gameObject.AddComponent<LayoutElement>();
        element.minHeight = 28f;
        element.preferredHeight = 28f;

        TMP_Text text = button.GetComponentInChildren<TMP_Text>();
        if (text != null)
        {
            text.alignment = TextAlignmentOptions.MidlineLeft;
            text.rectTransform.offsetMin = new Vector2(8f, 0f);
            text.rectTransform.offsetMax = new Vector2(-8f, 0f);
        }

        button.onClick.AddListener(() => Navigate(path));
    }

    private static void ClearList()
    {
        if (_listContent == null) return;

        for (int i = _listContent.childCount - 1; i >= 0; i--)
        {
            GameObject child = _listContent.GetChild(i).gameObject;
            child.SetActive(false);
            UnityEngine.Object.Destroy(child);
        }
    }

    private static void UseSelectedFolder()
    {
        if (string.IsNullOrEmpty(_pendingSlot)) return;

        if (!SkinLock.CanChangeLocal)
        {
            SetStatus("Skins locked by host.", GameTheme.WarningColor);
            return;
        }

        if (string.IsNullOrEmpty(_browserPath))
        {
            SetStatus("Select a folder first.", GameTheme.DangerColor);
            return;
        }

        int movedHead;
        string prepareError;
        if (!SkinImporter.PrepareSkinFolder(_browserPath, _pendingSlot, out movedHead, out prepareError,
                _browseSpecies))
        {
            SetStatus(prepareError, GameTheme.DangerColor);
            return;
        }

        SkinCheckResult check = SkinImporter.Check(_browserPath, _pendingSlot, _browseSpecies);
        if (!check.Ok)
        {
            SetStatus(string.Join("\n", check.Errors.Take(3)), GameTheme.DangerColor);
            return;
        }

        string backup;
        string error;
        if (!SkinImporter.Import(_browserPath, _pendingSlot, out backup, out error, _browseSpecies))
        {
            SetStatus("Import failed: " + error, GameTheme.DangerColor);
            return;
        }

        string message = "";
        if (movedHead > 0) message += "Moved " + movedHead + " Head sprites into Head.\n";
        message += "Imported " + check.TotalCount + " sprites into "
            + SpriteReplacerPlugin.SpeciesPageNames[_browseSpecies] + " / "
            + SlotFolders.DisplayName(_pendingSlot) + ".";
        Color messageColor = GameTheme.SuccessColor;

        if (check.Warnings.Count > 0)
        {
            var lines = new List<string>();
            lines.Add("Warnings (" + check.Warnings.Count + "):");
            foreach (string warning in check.Warnings) lines.Add("Warning: " + warning);
            message += "\n" + string.Join("\n", lines);
            messageColor = GameTheme.WarningColor;
        }

        if (!string.IsNullOrEmpty(backup)) SpriteReplacerPlugin.Log.LogInfo("Backup: " + backup);

        SetStatus(message, messageColor);
        if (_browseSpecies == SpriteReplacerPlugin.ActiveSpecies)
        {
            SpriteReplacerPlugin.SwitchToSlot(_pendingSlot, true);
        }
        else if (SkinLock.CanChangeLocal)
        {
            // Another species page only remembers the slot. The live body keeps its skin.
            SpriteReplacerPlugin.RememberSpeciesSlot(_browseSpecies, _pendingSlot);
        }

        BuildGrid();
    }

    private static void SetStatus(string text, Color color)
    {
        if (_statusText == null) return;
        _statusText.text = text;
        _statusText.color = color;

        if (_statusScroll != null)
        {
            _statusText.rectTransform.anchoredPosition = Vector2.zero;
            _statusScroll.verticalNormalizedPosition = 1f;
        }
    }

    internal static void ShowStatus(string text, Color color)
    {
        SetStatus(text, color);
    }

    internal static void CloseFolderBrowser()
    {
        if (_browserWindow != null) UnityEngine.Object.Destroy(_browserWindow);
        if (_browserBackdrop != null) UnityEngine.Object.Destroy(_browserBackdrop);

        _browserWindow = null;
        _browserBackdrop = null;
        _browserPath = null;
        _pendingSlot = null;
        _pathInput = null;
        _listContent = null;
        _listScroll = null;
        _statusText = null;
        _statusScroll = null;
    }

    internal static void CloseScaleEditor()
    {
        if (_scaleWindow != null) UnityEngine.Object.Destroy(_scaleWindow);
        if (_scaleBackdrop != null) UnityEngine.Object.Destroy(_scaleBackdrop);

        _scaleWindow = null;
        _scaleBackdrop = null;
        _scaleXInput = null;
        _scaleYInput = null;
        _hitboxToggle = null;
        _scaleStatus = null;
        _scaleSlot = null;
    }

    private static void OpenScaleEditor(string slot)
    {
        if (_canvas == null) return;

        CloseScaleEditor();
        _scaleSlot = slot;

        string root = SpriteReplacerPlugin.SlotDirectory(slot, _browseSpecies);
        SkinScaleSettings current = SkinScaleSettings.LoadFromFile(
            Path.Combine(root, SkinScaleSettings.FileName), null);
        _scaleHitbox = current.Hitbox;

        GameObject backdrop = new GameObject("SkinScaleBackdrop");
        backdrop.transform.SetParent(_canvas.transform, false);
        RectTransform backdropRect = backdrop.AddComponent<RectTransform>();
        SetRect(backdropRect, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        Image backdropImage = backdrop.AddComponent<Image>();
        backdropImage.color = new Color(0f, 0f, 0f, 0.7f);
        _scaleBackdrop = backdrop;

        GameObject window = new GameObject("SkinScaleWindow");
        window.transform.SetParent(_canvas.transform, false);
        RectTransform rect = window.AddComponent<RectTransform>();
        SetRect(rect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            Vector2.zero, new Vector2(460f, 330f));

        Image background = window.AddComponent<Image>();
        GameTheme.StylePanel(background);
        _scaleWindow = window;

        GameObject bar = new GameObject("HeaderBar");
        bar.transform.SetParent(window.transform, false);
        RectTransform barRect = bar.AddComponent<RectTransform>();
        SetRect(barRect, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
            Vector2.zero, new Vector2(0f, 44f));
        bar.AddComponent<Image>().color = GameTheme.HeaderColor;

        TextMeshProUGUI header = CreateText(bar.transform, "Header",
            "Scale " + SpriteReplacerPlugin.SpeciesPageNames[_browseSpecies] + " / "
                + SlotFolders.DisplayName(slot),
            20, GameTheme.TextColor, TextAlignmentOptions.MidlineLeft);
        SetRect(header.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
            new Vector2(-24f, 0f), Vector2.zero);

        TextMeshProUGUI labelX = CreateText(window.transform, "LabelX", "Scale X", 16,
            GameTheme.TextColor, TextAlignmentOptions.MidlineLeft);
        SetRect(labelX.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(24f, -66f), new Vector2(90f, 28f));

        _scaleXInput = CreateInputField(window.transform, "ScaleXInput");
        SetRect(_scaleXInput.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(120f, -66f), new Vector2(300f, 32f));
        _scaleXInput.text = current.ScaleX.ToString("0.####", System.Globalization.CultureInfo.InvariantCulture);
        _scaleXInput.placeholder.GetComponent<TextMeshProUGUI>().text = "1.0";

        TextMeshProUGUI labelY = CreateText(window.transform, "LabelY", "Scale Y", 16,
            GameTheme.TextColor, TextAlignmentOptions.MidlineLeft);
        SetRect(labelY.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(24f, -106f), new Vector2(90f, 28f));

        _scaleYInput = CreateInputField(window.transform, "ScaleYInput");
        SetRect(_scaleYInput.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(120f, -106f), new Vector2(300f, 32f));
        _scaleYInput.text = current.ScaleY.ToString("0.####", System.Globalization.CultureInfo.InvariantCulture);
        _scaleYInput.placeholder.GetComponent<TextMeshProUGUI>().text = "1.0";

        _hitboxToggle = CreateButton(window.transform, "HitboxToggle", "", GameTheme.TextColor, 14);
        SetRect(_hitboxToggle.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(24f, -150f), new Vector2(150f, 30f));
        _hitboxToggle.onClick.AddListener(ToggleScaleHitbox);
        UpdateScaleHitboxLabel();

        TextMeshProUGUI hint = CreateText(window.transform, "Hint",
            "1.0 = stock size. Hitbox also resizes the body collider.",
            12, GameTheme.MutedColor, TextAlignmentOptions.MidlineLeft);
        hint.enableWordWrapping = true;
        SetRect(hint.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(184f, -150f), new Vector2(250f, 30f));

        _scaleStatus = CreateText(window.transform, "ScaleStatus", "", 13,
            GameTheme.MutedColor, TextAlignmentOptions.MidlineLeft);
        _scaleStatus.enableWordWrapping = false;
        SetRect(_scaleStatus.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f),
            new Vector2(24f, -188f), new Vector2(-48f, 24f));

        Button save = CreateButton(window.transform, "Save", "Save", GameTheme.SuccessColor, 16);
        SetRect(save.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f),
            new Vector2(24f, 24f), new Vector2(130f, 32f));
        save.onClick.AddListener(SaveScale);

        Button reset = CreateButton(window.transform, "Reset", "Reset", GameTheme.WarningColor, 16);
        SetRect(reset.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f),
            new Vector2(166f, 24f), new Vector2(110f, 32f));
        reset.onClick.AddListener(ResetScale);

        Button close = CreateButton(window.transform, "Close", "Close", GameTheme.DangerColor, 16);
        SetRect(close.GetComponent<RectTransform>(), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f),
            new Vector2(-24f, 24f), new Vector2(90f, 32f));
        close.onClick.AddListener(CloseScaleEditor);
    }

    private static void ToggleScaleHitbox()
    {
        _scaleHitbox = !_scaleHitbox;
        UpdateScaleHitboxLabel();
    }

    private static void UpdateScaleHitboxLabel()
    {
        if (_hitboxToggle == null) return;
        TMP_Text label = _hitboxToggle.GetComponentInChildren<TMP_Text>();
        if (label == null) return;
        label.text = "Hitbox: " + (_scaleHitbox ? "ON" : "OFF");
        label.color = _scaleHitbox ? GameTheme.SuccessColor : GameTheme.MutedColor;
    }

    private static void SetScaleStatus(string text, Color color)
    {
        if (_scaleStatus == null) return;
        _scaleStatus.text = text;
        _scaleStatus.color = color;
    }

    private static string ScaleFilePath()
    {
        return Path.Combine(SpriteReplacerPlugin.SlotDirectory(_scaleSlot, _browseSpecies),
            SkinScaleSettings.FileName);
    }

    private static void ReloadScaleIfActive()
    {
        if (_browseSpecies == SpriteReplacerPlugin.ActiveSpecies &&
            SpriteReplacerPlugin.ActiveSlot == _scaleSlot)
        {
            SpriteReplacerPlugin.SwitchToSlot(_scaleSlot, true);
        }
    }

    private static void SaveScale()
    {
        if (_scaleSlot == null || _scaleXInput == null || _scaleYInput == null) return;

        if (!SkinScaleSettings.TryParseFloat(_scaleXInput.text, out float x))
        {
            SetScaleStatus("Scale X is not a number.", GameTheme.DangerColor);
            return;
        }
        if (!SkinScaleSettings.TryParseFloat(_scaleYInput.text, out float y))
        {
            SetScaleStatus("Scale Y is not a number.", GameTheme.DangerColor);
            return;
        }

        var settings = new SkinScaleSettings
        {
            ScaleX = SkinScaleSettings.ClampScale(x),
            ScaleY = SkinScaleSettings.ClampScale(y),
            Hitbox = _scaleHitbox
        };

        string path = ScaleFilePath();
        if (!SkinScaleSettings.SaveToFile(path, settings))
        {
            SetScaleStatus("Could not write " + path, GameTheme.DangerColor);
            return;
        }

        SetScaleStatus("Saved scaleX=" + settings.ScaleX + " scaleY=" + settings.ScaleY +
            " hitbox=" + settings.Hitbox, GameTheme.SuccessColor);
        if (SpriteReplacerPlugin.Log != null)
            SpriteReplacerPlugin.Log.LogInfo("Saved skin scale for " + path);

        ReloadScaleIfActive();
        BuildGrid();
    }

    private static void ResetScale()
    {
        if (_scaleSlot == null) return;

        string path = ScaleFilePath();
        SkinScaleSettings.TryDeleteFile(path);
        _scaleHitbox = false;
        UpdateScaleHitboxLabel();
        if (_scaleXInput != null) _scaleXInput.text = "1";
        if (_scaleYInput != null) _scaleYInput.text = "1";

        SetScaleStatus("Scale reset to 1x1, no hitbox change.", GameTheme.WarningColor);
        ReloadScaleIfActive();
        BuildGrid();
    }

    private static TextMeshProUGUI CreateText(Transform parent, string name, string text, int size, Color color,
        TextAlignmentOptions alignment)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        obj.AddComponent<RectTransform>();

        TextMeshProUGUI label = obj.AddComponent<TextMeshProUGUI>();
        label.font = GameTheme.Font;
        label.text = text;
        label.fontSize = size;
        label.color = color;
        label.alignment = alignment;
        label.enableWordWrapping = true;
        label.overflowMode = TextOverflowModes.Overflow;
        label.raycastTarget = false;
        return label;
    }

    private static Button CreateButton(Transform parent, string name, string label, Color labelColor, int fontSize)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        obj.AddComponent<RectTransform>();

        Image image = obj.AddComponent<Image>();
        GameTheme.StyleButton(image);

        Button button = obj.AddComponent<Button>();
        button.targetGraphic = image;
        button.colors = GameTheme.ButtonColors;

        TextMeshProUGUI text = CreateText(obj.transform, "Label", label, fontSize, labelColor,
            TextAlignmentOptions.Center);
        SetRect(text.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
            Vector2.zero, Vector2.zero);
        text.rectTransform.offsetMin = new Vector2(4f, 0f);
        text.rectTransform.offsetMax = new Vector2(-4f, 0f);
        text.enableWordWrapping = false;

        return button;
    }

    private static void SetRect(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot,
        Vector2 anchoredPosition, Vector2 sizeDelta)
    {
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = pivot;
        rect.anchoredPosition = anchoredPosition;
        rect.sizeDelta = sizeDelta;
    }
}
