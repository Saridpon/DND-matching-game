using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class DndMatchingGame : MonoBehaviour
{
    [Header("Board")]
    [SerializeField] private int rows = 4;
    [SerializeField] private int columns = 4;
    [SerializeField] private float revealSeconds = 0.75f;

    private readonly List<CardView> cards = new List<CardView>();
    private readonly List<CardData> cardPool = new List<CardData>
    {
        new CardData("Dragon", "dragon", 20, new Color32(146, 34, 34, 255)),
        new CardData("Wizard", "wizard", 18, new Color32(70, 67, 160, 255)),
        new CardData("Rogue", "rogue", 16, new Color32(42, 102, 87, 255)),
        new CardData("Paladin", "paladin", 17, new Color32(177, 132, 39, 255)),
        new CardData("Cleric", "cleric", 14, new Color32(210, 210, 185, 255)),
        new CardData("Bard", "bard", 15, new Color32(170, 69, 145, 255)),
        new CardData("Ranger", "ranger", 13, new Color32(65, 124, 61, 255)),
        new CardData("Barbarian", "barbarian", 19, new Color32(150, 70, 39, 255)),
        new CardData("Druid", "druid", 12, new Color32(83, 126, 73, 255)),
        new CardData("Warlock", "warlock", 11, new Color32(82, 47, 112, 255)),
        new CardData("Mimic", "mimic", 10, new Color32(122, 75, 52, 255)),
        new CardData("Beholder", "beholder", 21, new Color32(92, 55, 96, 255)),
    };

    private Transform gridRoot;
    private Text movesText;
    private Text matchesText;
    private Text statusText;
    private Button resetButton;
    private CardView firstPick;
    private CardView secondPick;
    private int moves;
    private int matches;
    private bool locked;

    private void Start()
    {
        BuildScene();
        NewGame();
    }

    private void BuildScene()
    {
        EnsureEventSystem();
        if (Camera.main != null)
        {
            Camera.main.backgroundColor = new Color32(29, 31, 36, 255);
        }

        Canvas canvas = CreateUiObject<Canvas>("Canvas", transform);
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = canvas.gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280, 720);
        scaler.matchWidthOrHeight = 0.5f;
        canvas.gameObject.AddComponent<GraphicRaycaster>();

        RectTransform root = canvas.GetComponent<RectTransform>();
        VerticalLayoutGroup page = canvas.gameObject.AddComponent<VerticalLayoutGroup>();
        page.padding = new RectOffset(28, 28, 22, 26);
        page.spacing = 16;
        page.childAlignment = TextAnchor.UpperCenter;
        page.childControlWidth = true;
        page.childControlHeight = true;

        Text title = CreateText("D20 Dungeon Match", root, 38, FontStyle.Bold, new Color32(244, 230, 196, 255));
        title.alignment = TextAnchor.MiddleCenter;
        title.raycastTarget = false;
        title.GetComponent<LayoutElement>().preferredHeight = 52;

        HorizontalLayoutGroup hud = CreateUiObject<HorizontalLayoutGroup>("Hud", root);
        hud.spacing = 18;
        hud.childAlignment = TextAnchor.MiddleCenter;
        hud.childControlWidth = false;
        hud.childControlHeight = true;
        RectTransform hudRect = hud.GetComponent<RectTransform>();
        hudRect.gameObject.AddComponent<LayoutElement>().preferredHeight = 44;

        movesText = CreatePillText("Moves: 0", hudRect);
        matchesText = CreatePillText("Matches: 0/8", hudRect);
        statusText = CreatePillText("Find each adventuring pair.", hudRect, 290);
        resetButton = CreateButton("New Deal", hudRect);
        resetButton.onClick.AddListener(NewGame);

        gridRoot = CreateUiObject<GridLayoutGroup>("Card Grid", root).transform;
        GridLayoutGroup grid = gridRoot.GetComponent<GridLayoutGroup>();
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = columns;
        grid.spacing = new Vector2(14, 14);
        grid.childAlignment = TextAnchor.MiddleCenter;
        grid.cellSize = new Vector2(170, 118);

        LayoutElement gridLayout = gridRoot.gameObject.AddComponent<LayoutElement>();
        gridLayout.flexibleHeight = 1;
        gridLayout.minHeight = 510;
    }

    private void NewGame()
    {
        StopAllCoroutines();
        firstPick = null;
        secondPick = null;
        moves = 0;
        matches = 0;
        locked = false;
        statusText.text = "Find each adventuring pair.";

        foreach (CardView card in cards)
        {
            Destroy(card.GameObject);
        }

        cards.Clear();
        List<CardData> deck = BuildDeck();

        for (int i = 0; i < deck.Count; i++)
        {
            CardData data = deck[i];
            CardView view = CreateCard(gridRoot, data);
            view.Button.onClick.AddListener(() => PickCard(view));
            cards.Add(view);
        }

        UpdateHud();
    }

    private List<CardData> BuildDeck()
    {
        List<CardData> choices = new List<CardData>(cardPool);
        Shuffle(choices);

        int pairCount = rows * columns / 2;
        List<CardData> deck = new List<CardData>(rows * columns);

        for (int pairId = 0; pairId < pairCount; pairId++)
        {
            CardData source = choices[pairId];
            int rolledValue = source.Value + Random.Range(-2, 3);
            CardData pair = new CardData(source.Name, source.ArtId, rolledValue, source.Color, pairId);
            deck.Add(pair);
            deck.Add(pair);
        }

        Shuffle(deck);
        return deck;
    }

    private void PickCard(CardView card)
    {
        if (locked || card.IsMatched || card.IsRevealed)
        {
            return;
        }

        card.Reveal();

        if (firstPick == null)
        {
            firstPick = card;
            statusText.text = "Choose its matching companion.";
            return;
        }

        secondPick = card;
        moves++;

        if (firstPick.PairId == secondPick.PairId)
        {
            firstPick.MarkMatched();
            secondPick.MarkMatched();
            matches++;
            statusText.text = "Matched: " + firstPick.CardName + "!";
            firstPick = null;
            secondPick = null;
            UpdateHud();

            if (matches == rows * columns / 2)
            {
                statusText.text = "Dungeon cleared in " + moves + " moves!";
            }
        }
        else
        {
            locked = true;
            statusText.text = "Not a match. Try again.";
            UpdateHud();
            StartCoroutine(HideUnmatchedCards());
        }
    }

    private IEnumerator HideUnmatchedCards()
    {
        yield return new WaitForSeconds(revealSeconds);
        firstPick.Hide();
        secondPick.Hide();
        firstPick = null;
        secondPick = null;
        locked = false;
        statusText.text = "Find each adventuring pair.";
    }

    private void UpdateHud()
    {
        movesText.text = "Moves: " + moves;
        matchesText.text = "Matches: " + matches + "/" + (rows * columns / 2);
    }

    private CardView CreateCard(Transform parent, CardData data)
    {
        Button button = CreateButton("", parent);
        RectTransform rect = button.GetComponent<RectTransform>();
        rect.gameObject.name = "Card - " + data.Name;

        Image image = button.GetComponent<Image>();
        image.color = new Color32(54, 57, 68, 255);

        VerticalLayoutGroup layout = button.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(10, 10, 10, 10);
        layout.spacing = 4;
        layout.childAlignment = TextAnchor.MiddleCenter;

        Image art = CreateUiObject<Image>("Card Art", rect);
        art.preserveAspect = true;
        art.raycastTarget = false;
        art.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1;

        Image valueBadge = CreateUiObject<Image>("Value Badge", rect);
        valueBadge.color = new Color32(20, 20, 24, 210);
        LayoutElement badgeLayout = valueBadge.gameObject.AddComponent<LayoutElement>();
        badgeLayout.preferredWidth = 88;
        badgeLayout.preferredHeight = 28;

        Text value = CreateText("?", valueBadge.transform, 18, FontStyle.Bold, Color.white);
        value.raycastTarget = false;
        RectTransform valueRect = value.GetComponent<RectTransform>();
        valueRect.anchorMin = Vector2.zero;
        valueRect.anchorMax = Vector2.one;
        valueRect.offsetMin = Vector2.zero;
        valueRect.offsetMax = Vector2.zero;

        CardView card = new CardView(data, button, image, art, value);
        card.Hide();
        return card;
    }

    private static T CreateUiObject<T>(string objectName, Transform parent) where T : Component
    {
        GameObject obj = new GameObject(objectName, typeof(RectTransform));
        obj.transform.SetParent(parent, false);
        return obj.AddComponent<T>();
    }

    private static Text CreateText(string text, Transform parent, int size, FontStyle style, Color color)
    {
        Text label = CreateUiObject<Text>(text, parent);
        label.text = text;
        label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        label.fontSize = size;
        label.fontStyle = style;
        label.color = color;
        label.alignment = TextAnchor.MiddleCenter;
        label.horizontalOverflow = HorizontalWrapMode.Wrap;
        label.verticalOverflow = VerticalWrapMode.Truncate;
        label.gameObject.AddComponent<LayoutElement>().preferredHeight = size + 8;
        return label;
    }

    private static Text CreatePillText(string text, Transform parent, float width = 150)
    {
        Image background = CreateUiObject<Image>("Hud Pill", parent);
        background.color = new Color32(54, 57, 68, 255);

        LayoutElement layout = background.gameObject.AddComponent<LayoutElement>();
        layout.preferredWidth = width;
        layout.preferredHeight = 38;

        Text label = CreateText(text, background.transform, 18, FontStyle.Bold, new Color32(244, 230, 196, 255));
        label.raycastTarget = false;

        RectTransform labelRect = label.GetComponent<RectTransform>();
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = Vector2.zero;
        labelRect.offsetMax = Vector2.zero;

        return label;
    }

    private static Button CreateButton(string text, Transform parent)
    {
        Button button = CreateUiObject<Button>(string.IsNullOrEmpty(text) ? "Button" : text, parent);
        Image image = button.gameObject.AddComponent<Image>();
        image.color = new Color32(92, 62, 49, 255);
        button.targetGraphic = image;

        LayoutElement layout = button.gameObject.AddComponent<LayoutElement>();
        layout.preferredWidth = string.IsNullOrEmpty(text) ? 170 : 128;
        layout.preferredHeight = string.IsNullOrEmpty(text) ? 118 : 38;

        if (!string.IsNullOrEmpty(text))
        {
            Text label = CreateText(text, button.transform, 18, FontStyle.Bold, new Color32(255, 246, 224, 255));
            label.raycastTarget = false;
        }

        return button;
    }

    private static void EnsureEventSystem()
    {
        if (FindObjectOfType<EventSystem>() != null)
        {
            return;
        }

        GameObject eventSystem = new GameObject("EventSystem");
        eventSystem.AddComponent<EventSystem>();
        eventSystem.AddComponent<StandaloneInputModule>();
    }

    private static void Shuffle<T>(IList<T> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int swapIndex = Random.Range(0, i + 1);
            T temp = list[i];
            list[i] = list[swapIndex];
            list[swapIndex] = temp;
        }
    }

    private struct CardData
    {
        public readonly string Name;
        public readonly string ArtId;
        public readonly int Value;
        public readonly Color Color;
        public readonly int PairId;

        public CardData(string name, string artId, int value, Color color, int pairId = -1)
        {
            Name = name;
            ArtId = artId;
            Value = value;
            Color = color;
            PairId = pairId;
        }
    }

    private class CardView
    {
        private readonly Button button;
        private readonly Image image;
        private readonly Image artImage;
        private readonly Text valueText;
        private readonly CardData data;
        private readonly Sprite frontSprite;
        private readonly Sprite backSprite;

        public Button Button => button;
        public GameObject GameObject => button.gameObject;
        public int PairId => data.PairId;
        public string CardName => data.Name;
        public bool IsRevealed { get; private set; }
        public bool IsMatched { get; private set; }

        public CardView(CardData cardData, Button cardButton, Image cardImage, Image art, Text value)
        {
            data = cardData;
            button = cardButton;
            image = cardImage;
            artImage = art;
            valueText = value;
            frontSprite = LoadCardSprite("CardArt/" + data.ArtId);
            backSprite = LoadCardSprite("CardArt/card_back");
        }

        public void Reveal()
        {
            IsRevealed = true;
            image.color = data.Color;
            artImage.sprite = frontSprite;
            valueText.text = data.Value.ToString();
        }

        public void Hide()
        {
            IsRevealed = false;
            image.color = new Color32(54, 57, 68, 255);
            artImage.sprite = backSprite;
            valueText.text = "?";
        }

        public void MarkMatched()
        {
            IsMatched = true;
            button.interactable = false;
            image.color = Color.Lerp(data.Color, Color.white, 0.28f);
            valueText.text = data.Value.ToString();
        }

        private static Sprite LoadCardSprite(string resourcePath)
        {
            Texture2D texture = Resources.Load<Texture2D>(resourcePath);
            if (texture == null)
            {
                return null;
            }

            Rect rect = new Rect(0, 0, texture.width, texture.height);
            Vector2 pivot = new Vector2(0.5f, 0.5f);
            return Sprite.Create(texture, rect, pivot);
        }
    }
}
