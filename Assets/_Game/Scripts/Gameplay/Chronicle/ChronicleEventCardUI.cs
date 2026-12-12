using UnityEngine;
using UnityEngine.UI;
using TMPro;

public sealed class ChronicleEventCardUI : MonoBehaviour
{
    public Image illustration;
    public TMP_Text title,description;
    public ChronicleDragHandler drag;
    public void Bind(ChroniclePuzzleData.Entry item)
    {
        title.text=item.title;
        description.text=item.description;
        ChroniclePuzzleUI.Illustrate(illustration,item.sprite);
    }
}
