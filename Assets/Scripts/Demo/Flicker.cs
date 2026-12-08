using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// La luz de la rueda de reconocimiento baja un momento de vez en cuando
public class Flicker : MonoBehaviour
{
    [SerializeField] Image shade;            // negra y transparente, encima de la rueda
    [SerializeField] float minWait = 1.5f;   // segundos entre un parpadeo y otro
    [SerializeField] float maxWait = 4f;
    [SerializeField] float darkest = 0.55f;

    void OnEnable()
    {
        SetShade(0f);
        StartCoroutine(Blink());
    }

    IEnumerator Blink()
    {
        while (true)
        {
            yield return new WaitForSeconds(Random.Range(minWait, maxWait));
            int times = Random.Range(1, 4); // de uno a tres seguidos
            for (int i = 0; i < times; i++)
            {
                SetShade(Random.Range(darkest * 0.6f, darkest));
                yield return new WaitForSeconds(Random.Range(0.08f, 0.15f));
                SetShade(0f);
                yield return new WaitForSeconds(Random.Range(0.45f, 0.7f));
            }
        }
    }

    void SetShade(float alpha)
    {
        shade.color = new Color(0f, 0f, 0f, alpha);
    }
}