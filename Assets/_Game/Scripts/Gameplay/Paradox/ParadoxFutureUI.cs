using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public sealed class ParadoxFutureUI : MonoBehaviour
{
    [Serializable]
    public sealed class MazeView
    {
        public GameObject root;
        public Button[] tiles;
        public TMP_Text[] labels;
    }

    [SerializeField] private ParadoxController puzzle;
    [SerializeField] private GameObject overlay, panel, completion;
    [SerializeField] private TMP_Text stageText, anchorStatus;
    [SerializeField] private Image orb;
    [SerializeField] private TMP_Text anchorLabel;
    private int displayedReset = -1;
    [SerializeField] private MazeView[] mazes;
    [SerializeField] private ParadoxGateUI[] gates;
    private readonly ParadoxMazeController maze = new();
    private bool aimingAnchor;

    public void Configure(ParadoxController controller, GameObject backdrop, GameObject view, GameObject finished,
        TMP_Text stage, TMP_Text status, Image energy, Button anchor, MazeView[] layouts, ParadoxGateUI[] indicators)
    {
        puzzle = controller; overlay = backdrop; panel = view; completion = finished;
        stageText = stage; anchorStatus = status; orb = energy; anchorLabel = anchor.GetComponentInChildren<TMP_Text>(); mazes = layouts; gates = indicators;
    }

    private void OnEnable() { if (puzzle != null) puzzle.Changed += Refresh; }
    private void OnDisable()
    {
        if (puzzle != null) puzzle.Changed -= Refresh;
        if (panel != null && panel.activeSelf) Close();
    }

    public void Open()
    {
        if (UIManager.Instance == null || !UIManager.Instance.TryOpenExternalPanel(Close)) return;
        panel.SetActive(true);
        overlay.SetActive(true);
        Refresh();
    }

    public void Close()
    {
        aimingAnchor = false;
        panel.SetActive(false);
        overlay.SetActive(false);
        completion.SetActive(false);
        if (UIManager.Instance != null) UIManager.Instance.CloseExternalPanel(Close);
    }

    public void ToggleAnchor()
    {
        if (!panel.activeSelf || puzzle.Complete) return;
        if (puzzle.State.Anchor >= 0) puzzle.SetAnchor(-1);
        else { aimingAnchor = !aimingAnchor; Refresh(); }
    }

    public void ResetStage() { if (panel.activeSelf && !puzzle.Complete) puzzle.ResetStage(); }

    public void ClickTile(int index)
    {
        if (!panel.activeSelf || puzzle.Complete) return;
        if (aimingAnchor)
        {
            var data = puzzle.StageData(puzzle.State.Stage);
            char tile = data.Tile(index);
            if (tile < '1' || tile > '6' || (puzzle.State.Gates & (1 << (tile - '1'))) == 0) return;
            aimingAnchor = false;
            puzzle.SetAnchor(tile - '1');
            Refresh();
            return;
        }
        if (maze.TryMove(index, puzzle)) Refresh();
    }

    private void Update()
    {
        var keyboard = Keyboard.current;
        if (!panel.activeSelf || !puzzle.IsSpawned || puzzle.Complete || keyboard == null || aimingAnchor) return;
        int current = maze.Position;
        int width = puzzle.StageData(puzzle.State.Stage).Width;
        if (keyboard.upArrowKey.wasPressedThisFrame) ClickTile(current - width);
        else if (keyboard.downArrowKey.wasPressedThisFrame) ClickTile(current + width);
        else if (keyboard.leftArrowKey.wasPressedThisFrame) ClickTile(current - 1);
        else if (keyboard.rightArrowKey.wasPressedThisFrame) ClickTile(current + 1);
    }

    private void Refresh()
    {
        if (!panel.activeSelf) return;
        if (!puzzle.IsSpawned) { Close(); return; }
        completion.SetActive(puzzle.Complete);
        if (puzzle.Complete) return;
        var state = puzzle.State;
        var data = puzzle.StageData(state.Stage);
        if (displayedReset != state.ResetId)
        {
            displayedReset = state.ResetId;
            aimingAnchor = false;
        }
        maze.Refresh(state, data);
        var view = mazes[state.Stage];
        for (int i = 0; i < mazes.Length; i++) mazes[i].root.SetActive(i == state.Stage);
        string required = "";
        for (int i = 0; i < gates.Length; i++)
            if ((data.RequiredGates & (1 << i)) != 0) required += $" G{i + 1}";
        stageText.text = $"Stage {state.Stage + 1}/{puzzle.StageCount}  |  {data.Title}  |  Bridge needs{required}";
        anchorStatus.text = state.Anchor >= 0 ? $"Anchor: G{state.Anchor + 1} locked open" :
            aimingAnchor ? "Select an open gate on the board." : "Anchor available";
        anchorLabel.text = state.Anchor >= 0 ? "Release Anchor" : "Temporal Anchor";
        for (int i = 0; i < gates.Length; i++) gates[i].Present(i, state.Gates, state.Anchor);
        for (int i = 0; i < view.tiles.Length; i++)
        {
            char tile = data.Tile(i);
            bool passable = ParadoxMazeController.Walkable(tile, state.Gates, data.RequiredGates);
            bool isGate = tile >= '1' && tile <= '6';
            bool pinned = isGate && tile - '1' == state.Anchor;
            if (tile == '#') continue;
            view.tiles[i].image.color = pinned ? new Color(.65f, .44f, .2f) :
                passable ? new Color(.21f, .29f, .43f) : new Color(.31f, .13f, .38f);
            if (isGate) view.labels[i].text = pinned ? $"G{tile} *" : $"G{tile}";
            else if (tile == 'X') view.labels[i].text = passable ? "Bridge" : "Sealed";
        }
        orb.rectTransform.SetParent(view.tiles[maze.Position].transform, false);
        orb.rectTransform.anchoredPosition = Vector2.zero;
    }
}

