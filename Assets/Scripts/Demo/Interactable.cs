using UnityEngine;

// Algo del campus que se usa con E, como un sospechoso, un objeto o una puerta
// sale encima el aviso de la E con lo que hace
public abstract class Interactable : MonoBehaviour
{
    // lo que pasa al pulsar E, hablar, mirar o cruzar
    public abstract string Verb { get; }

    // aqui sale el aviso de la E y en los sospechosos su burbuja
    public Vector3 Head
    {
        get
        {
            float top = transform.position.y;
            foreach (SpriteRenderer part in GetComponentsInChildren<SpriteRenderer>())
                top = Mathf.Max(top, part.bounds.max.y);
            return new Vector3(transform.position.x, top, 0f);
        }
    }
}