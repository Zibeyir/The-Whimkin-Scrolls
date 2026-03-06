using UnityEngine;
using UnityEngine.UI;

public class Card : MonoBehaviour
{
    [SerializeField] GameObject cardBkg, text, image;
    [SerializeField] AnimationClip cardClip;

    void Start()
    {
        
    }

    void Update()
    {
        
    }

    public void FlipCard()
    {
        //cardBkg.GetComponent<Animator>().Play();
        //text.GetComponent<Animator>().Play();
        //image.GetComponent<Animator>().Play();
    }
}
