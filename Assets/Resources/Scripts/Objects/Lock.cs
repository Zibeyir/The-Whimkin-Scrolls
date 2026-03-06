using UnityEngine;
using UnityEngine.UI;

public class Lock : MonoBehaviour
{
    public bool locked;

    public Sprite[] lockSprites;


    void Start()
    {
        //TODO game manager guardado del LOCK
    }

    // Update is called once per frame
    void Update()
    {
        if (locked)
        {
            gameObject.GetComponent<Image>().sprite = lockSprites[0];
        }
        else
        {
            gameObject.GetComponent<Image>().sprite = lockSprites[1];
        }
    }
}
