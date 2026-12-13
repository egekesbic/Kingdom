using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public sealed class ChronicleEvidenceJournal : MonoBehaviour
{
    public ChronicleEvidenceInteractable[] lightEvidenceBooks,darkEvidenceBooks;
    public TMP_Text title,content,count;
    public Image icon;
    public GameObject[] diagrams;
    public Image[] ticks;
    public void Diagram(string id,bool reading)
    {
        if(diagrams==null||diagrams.Length!=12)return;
        for(int i=0;i<12;i++)diagrams[i].SetActive((i>=6)==reading&&diagrams[i].name==id);
        for(int i=0;i<3;i++)ticks[i].enabled=Found(i);
    }
    public GameObject locked;
    public ScrollRect scroll;
    readonly HashSet<string> collected=new();
    ChronicleEvidenceInteractable[] books;
    int index;
    Sprite fallback;
    Color tint;
    public int Count=>collected.Count;
    public bool Found(int i)=>books!=null && collected.Contains(books[i].evidence.evidenceId);
    public string Current=>books[index].evidence.evidenceId;
    public bool Ready => collected.Count==3;
    public void Initialize(bool dark)
    {
        books=dark?darkEvidenceBooks:lightEvidenceBooks;
        fallback=icon.sprite;
        tint=fallback?Color.white:icon.color;
        collected.Clear();
        index=0;
    }
    public void Collect(ChronicleEvidenceInteractable book)
    {
        int position=System.Array.IndexOf(books,book);
        if(position<0) return;
        index=position;
        collected.Add(book.evidence.evidenceId);
    }
    public void Previous(){Turn(2);}
    public void Next(){Turn(1);}
    void Turn(int by)
    {
        for(int i=0;i<3;i++){index=(index+by)%3;if(Found(index))break;}
        ShowPage();
    }
    public void ShowPage()
    {
        var item=books[index].evidence;
        bool found=collected.Contains(item.evidenceId);
        count.text=$"Evidence Journal   /   {collected.Count} of 3 collected";
        title.text=found?item.evidenceTitle:"Locked memory "+(index+1);
        content.text=found?item.evidenceContent:"Search the library shelves.";
        locked.SetActive(!found);Diagram(found?item.evidenceId:"",false);
        icon.enabled=found;
        var art=found ? books[index].Illustration : null;
        icon.sprite=art ? art : fallback;
        icon.color=icon.sprite ? Color.white : tint;
        scroll.StopMovement();
        scroll.content.anchoredPosition=Vector2.zero;
    }
}
