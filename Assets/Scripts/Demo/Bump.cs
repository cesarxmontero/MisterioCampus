using System.Collections;
using UnityEngine;

// El botón de la libreta da un saltito y saca un +1 que sube y se apaga al apuntar una pista
public class Bump : MonoBehaviour
{
    const float Duration = 0.8f; // lo que dura todo
    const float JumpPart = 0.3f; // el saltito es solo al principio
    const float Grow = 0.15f;    // lo que crece el botón
    const float Rise = 24f;      // lo que sube el +1

    [SerializeField] CanvasGroup plusOne;
    RectTransform plusBox;
    Vector3 size;
    Vector2 plusStart;

    void Awake()
    {
        size = transform.localScale;
        plusBox = (RectTransform)plusOne.transform;
        plusStart = plusBox.anchoredPosition;
        Rest();
    }

    // si se esconde a medias se queda como al principio
    void OnDisable()
    {
        Rest();
    }

    public void Play()
    {
        StopAllCoroutines();
        StartCoroutine(Jump());
    }

    IEnumerator Jump()
    {
        for (float t = 0f; t < 1f; t += Time.deltaTime / Duration)
        {
            float jump = t < JumpPart ? Mathf.Sin(t / JumpPart * Mathf.PI) : 0f;
            transform.localScale = size * (1f + Grow * jump);
            float rise = 1f - (1f - t) * (1f - t); // sube rapido y luego frena
            plusBox.anchoredPosition = plusStart + new Vector2(0f, Rise * rise);
            plusOne.alpha = 1f - t * t;
            yield return null;
        }
        Rest();
    }

    void Rest()
    {
        transform.localScale = size;
        plusBox.anchoredPosition = plusStart;
        plusOne.alpha = 0f;
    }
}