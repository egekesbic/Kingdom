using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class ParadoxGateUI : MonoBehaviour
{
    [SerializeField] private Image fill, lockIcon;
    [SerializeField] private TMP_Text label;
    [SerializeField] private Color closed = new(.28f, .16f, .35f);
    [SerializeField] private Color open = new(.23f, .43f, .48f);
    [SerializeField] private Color anchored = new(.65f, .44f, .2f);

    public void Configure(Image image, TMP_Text text, Image icon)
    {
        fill = image;
        label = text;
        lockIcon = icon;
    }

    public void Present(int gate, int mask, int anchor)
    {
        bool pinned = anchor == gate;
        lockIcon.gameObject.SetActive(pinned);
        bool passable = (mask & (1 << gate)) != 0;
        fill.color = pinned ? anchored : passable ? open : closed;
        label.text = pinned ? $"G{gate + 1}  [LOCKED OPEN]" : passable ? $"G{gate + 1}  OPEN" : $"G{gate + 1}  CLOSED";
    }
}

