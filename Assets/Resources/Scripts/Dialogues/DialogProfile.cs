using UnityEngine;
using UnityEngine.UI;

[CreateAssetMenu(fileName = "New Dialog", menuName = "New Dialog Profile", order = 1)]
public class DialogProfile : ScriptableObject
{
    public string dialogName;
    public Image profilePicture;

    [TextArea(3, 10)]
    public string[] sentences;

    public AudioClip[] voiceOverList;

    public Image[] expressionsList;

}
