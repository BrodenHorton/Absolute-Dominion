using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// A Minecraft-style command line for testing. Press T to open it, or / to open it with the
/// slash already typed. Enter runs the command and closes it; Escape closes it.
/// Up and Down step through the most recent commands.
/// Only available in the editor and development builds.
/// </summary>
public class DebugCommandLine : MonoBehaviour
{
    private const string InputName = "DebugCommandInput";
    private const float ReferenceHeight = 720f; // Keeps the text the same size at any resolution.
    private const float Margin = 4f;
    private const float LineHeight = 28f;
    private const float MessageWidth = 520f;
    private const float MessageSeconds = 10f;
    private const int MaxMessages = 10;
    private const int MaxHistory = 10;
    private static readonly Color BackgroundColor = new Color(0f, 0f, 0f, 0.5f);
    private static readonly string ManaUsage = $"/mana <0-{PlayerState.MaxMana}>";

    [SerializeField] private GameSetup game;

    private readonly List<(string text, float time)> messages = new List<(string text, float time)>();
    private readonly List<string> history = new List<string>(); // Oldest first.
    private EventSystem pausedEventSystem;
    private GUIStyle textStyle;
    private bool isOpen;
    private bool moveCursorToEnd;
    private string input = "";
    private int historyIndex; // history.Count while on the unsent text rather than an old command.
    private string unsentInput = "";

    private void Awake()
    {
        if (!Debug.isDebugBuild) enabled = false;
    }

    private void OnDisable() => Close();

    private void OnGUI()
    {
        // Handled before the text field so these keys are never typed into it.
        if (Event.current.type == EventType.KeyDown) HandleKey(Event.current);

        textStyle ??= new GUIStyle(GUI.skin.label)
        {
            fontSize = 18,
            alignment = TextAnchor.MiddleLeft,
            wordWrap = false,
            padding = new RectOffset(6, 6, 0, 0)
        };

        float scale = Screen.height / ReferenceHeight;
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
        var bar = new Rect(Margin, ReferenceHeight - Margin - LineHeight, Screen.width / scale - Margin * 2f, LineHeight);

        DrawMessages(bar);
        // Drawing the text field during a key press that was already handled makes it lose focus,
        // and it selects all its text when it gets focus back.
        if (isOpen && Event.current.type != EventType.Used) DrawInput(bar);
    }

    private void HandleKey(Event key)
    {
        if (isOpen && (key.keyCode == KeyCode.Return || key.keyCode == KeyCode.KeypadEnter))
        {
            Submit();
            key.Use();
        }
        else if (key.character == '\n')
        {
            // Enter also sends a character, separately from the key.
            key.Use();
        }
        else if (isOpen && key.keyCode == KeyCode.Escape)
        {
            Close();
            key.Use();
        }
        else if (isOpen && key.keyCode == KeyCode.UpArrow)
        {
            ShowHistory(historyIndex - 1);
            key.Use();
        }
        else if (isOpen && key.keyCode == KeyCode.DownArrow)
        {
            ShowHistory(historyIndex + 1);
            key.Use();
        }
        // Opened by characters rather than keys, so / works on every keyboard layout and the
        // T that opens the command line isn't typed into it.
        else if (!isOpen && (key.character == 't' || key.character == 'T'))
        {
            Open("");
            key.Use();
        }
        else if (!isOpen && key.character == '/')
        {
            Open("/");
            key.Use();
        }
    }

    private void Open(string text)
    {
        isOpen = true;
        input = text;
        historyIndex = history.Count;
        moveCursorToEnd = true;

        // The board ignores the mouse and keyboard while a command is being typed.
        pausedEventSystem = EventSystem.current;
        if (pausedEventSystem != null)
        {
            // Otherwise the Enter that runs a command could also press the last clicked button.
            pausedEventSystem.SetSelectedGameObject(null);
            pausedEventSystem.enabled = false;
        }
    }

    private void Close()
    {
        isOpen = false;
        input = "";
        if (pausedEventSystem != null) pausedEventSystem.enabled = true;
        pausedEventSystem = null;
    }

    private void Submit()
    {
        AddToHistory(input);
        string message = Run(input);
        if (message != "")
        {
            messages.Add((message, Time.unscaledTime));
            if (messages.Count > MaxMessages) messages.RemoveAt(0);
        }
        Close();
    }

    private void AddToHistory(string command)
    {
        command = command.Trim();
        if (command == "") return;
        // Repeating a command doesn't fill the history with copies of it.
        if (history.Count > 0 && history[history.Count - 1] == command) return;

        history.Add(command);
        if (history.Count > MaxHistory) history.RemoveAt(0);
    }

    // Going down past the newest command brings back what was being typed.
    private void ShowHistory(int index)
    {
        if (index < 0 || index > history.Count) return;

        if (historyIndex == history.Count) unsentInput = input;
        historyIndex = index;
        input = index == history.Count ? unsentInput : history[index];
        moveCursorToEnd = true;
    }

    private void DrawInput(Rect bar)
    {
        DrawBackground(bar);
        GUI.SetNextControlName(InputName);
        input = GUI.TextField(bar, input, textStyle);
        GUI.FocusControl(InputName);

        // Focusing selects all the text, so typing would replace the opening slash.
        // Done on layout too, so the cursor is already in place when the text is drawn.
        bool isRepaint = Event.current.type == EventType.Repaint;
        if (moveCursorToEnd && (isRepaint || Event.current.type == EventType.Layout) && GUI.GetNameOfFocusedControl() == InputName)
        {
            var editor = (TextEditor)GUIUtility.GetStateObject(typeof(TextEditor), GUIUtility.keyboardControl);
            editor.MoveTextEnd();
            if (isRepaint) moveCursorToEnd = false;
        }
    }

    // Newest at the bottom. Old messages are hidden until the command line is opened again.
    private void DrawMessages(Rect bar)
    {
        var line = new Rect(bar.x, bar.y - Margin, MessageWidth, LineHeight);
        for (int i = messages.Count - 1; i >= 0; i--)
        {
            if (!isOpen && Time.unscaledTime - messages[i].time > MessageSeconds) return;

            line.y -= LineHeight;
            DrawBackground(line);
            GUI.Label(line, messages[i].text, textStyle);
        }
    }

    private static void DrawBackground(Rect area) =>
        GUI.DrawTexture(area, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, BackgroundColor, 0f, 0f);

    /// <summary>Runs one command and returns the text to show for it.</summary>
    private string Run(string command)
    {
        string[] words = command.Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
        if (words.Length == 0) return "";

        switch (words[0].ToLowerInvariant())
        {
            case "/mana": return SetMana(words);
            default: return Error($"Unknown command: {words[0]}. Try {ManaUsage}");
        }
    }

    private string SetMana(string[] words)
    {
        if (words.Length != 2 || !int.TryParse(words[1], out int value) || value < 0 || value > PlayerState.MaxMana)
            return Error($"Usage: {ManaUsage}");
        if (game.Player == null) return Error("The game has not started.");

        game.SetPlayerMana(value);
        return $"Player mana set to {value}.";
    }

    private static string Error(string text) => $"<color=#FF5555>{text}</color>";
}
