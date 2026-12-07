using TMPro;
using UnityEngine;

// El aviso de la E
public class Prompt : MonoBehaviour
{
    const float Gap = 20f;      // espacio entre la cosa y el aviso
    const float Bob = 4f;       // lo que sube al flotar
    const float BobTime = 1.2f; // lo que tarda en subir o en bajar

    [SerializeField] TMP_Text verb; // hablar mirar o cruzar

    Interactable target;

    public void Show(Interactable thing)
    {
        if (thing == target)
            return;
        target = thing;
        verb.text = thing.Verb;
        gameObject.SetActive(true);
    }

    public void Hide()
    {
        target = null;
        gameObject.SetActive(false);
    }

    void LateUpdate()
    {
        Camera cam = Camera.main;
        if (target == null || cam == null)
            return;
        float scale = transform.parent.lossyScale.x; 
        float up = Bob * (1f - Mathf.Cos(Time.time * Mathf.PI / BobTime)) / 2f;
        Vector3 point = cam.WorldToScreenPoint(target.Head);
        transform.position = new Vector3(point.x, point.y + (Gap + up) * scale, 0f);
    }
}