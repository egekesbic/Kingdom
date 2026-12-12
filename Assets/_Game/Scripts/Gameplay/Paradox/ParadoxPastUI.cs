using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class ParadoxPastUI : MonoBehaviour
{
    [SerializeField] private ParadoxController puzzle;
    [SerializeField] private GameObject overlay, panel, completion;
    [SerializeField] private TMP_Text stageText, stability;
    [SerializeField] private TMP_Text[] states;
    [SerializeField] private Image[] stateImages;
    [SerializeField] private Button undoButton;

    public void Configure(ParadoxController controller, GameObject backdrop, GameObject view, GameObject finished,
        TMP_Text stage, TMP_Text stabilityText, TMP_Text[] indicators, Image[] images, Button undo)
    {
        puzzle = controller; overlay = backdrop; panel = view; completion = finished;
        stageText = stage; stability = stabilityText; states = indicators; stateImages = images; undoButton = undo;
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
        panel.SetActive(false);
        overlay.SetActive(false);
        completion.SetActive(false);
        if (UIManager.Instance != null) UIManager.Instance.CloseExternalPanel(Close);
    }

    public void Mechanism(int index)
    {
        if (panel.activeSelf && !puzzle.Complete)
            puzzle.SetMechanism(index, (puzzle.State.Bits & (1 << index)) == 0);
    }
    public void Undo() { if (panel.activeSelf && !puzzle.Complete) puzzle.Undo(); }
    public void ResetStage() { if (panel.activeSelf && !puzzle.Complete) puzzle.ResetStage(); }

    private void Refresh()
    {
        if (!panel.activeSelf) return;
        if (!puzzle.IsSpawned) { Close(); return; }
        completion.SetActive(puzzle.Complete);
        if (puzzle.Complete) return;
        var state = puzzle.State;
        var data = puzzle.StageData(state.Stage);
        stageText.text = $"Stage {state.Stage + 1}/{puzzle.StageCount}  |  {data.Title}";
        stability.text = (state.Gates & data.RequiredGates) == data.RequiredGates ?
            "Temporal Stability: Bridge stable" : "Temporal Stability: Bridge unstable";
        for (int i = 0; i < states.Length; i++)
        {
            bool active = (state.Bits & (1 << i)) != 0;
            states[i].text = active ? "Active" : "Inactive";
            stateImages[i].color = active ? new Color(.56f, .36f, .11f) : new Color(.21f, .15f, .1f);
        }
        undoButton.interactable = state.CanUndo;
    }
}
