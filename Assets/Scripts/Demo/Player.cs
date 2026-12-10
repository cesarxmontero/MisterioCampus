using UnityEngine;
using UnityEngine.InputSystem;

// El personaje que se mueve por el campus. A y D (o las flechas) lo mueven a izquierda y derecha
// La partida decide cuándo se puede mover y dónde aparece al cruzar una puerta
public class Player : MonoBehaviour
{
    [SerializeField] float speed = 5f;   // unidades por segundo
    [SerializeField] float limit = 8.9f; // hasta dónde puede llegar desde el centro de la sala
    const float Sway = 2.5f;
    const float BreathTime = 3.4f;  // respira cuando está quieto
    const float BreathSize = 0.01f;

    public bool CanMove; // se apaga cuando hay una pantalla encima como la libreta
    public Vector3 Head => new Vector3(transform.position.x, sprite.bounds.max.y, 0f);  // donde sale su burbuja
    SpriteRenderer sprite;
    float baseY;
    float walkTime;
    int steps;
    Vector3 baseScale;

    void Awake()
    {
        sprite = GetComponent<SpriteRenderer>();
        baseY = transform.position.y;
        baseScale = transform.localScale;
    }

    void Update()
    {
        float direction = 0f;
        Keyboard keyboard = Keyboard.current;
        if (CanMove && keyboard != null)
        {
            if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed)
                direction -= 1f;
            if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed)
                direction += 1f;
        }

        Vector3 position = transform.position;
        position.x = Mathf.Clamp(position.x + direction * speed * Time.deltaTime, -limit, limit);

        // Mira hacia donde anda y da un pequeño bote al caminar, así se nota que anda sin tener animación
        if (direction != 0f)
        {
            sprite.flipX = direction > 0f; // su dibujo mira a la izquierda
            walkTime += Time.deltaTime;
        }
        else
            walkTime = 0f;
        position.y = baseY + Mathf.Abs(Mathf.Sin(walkTime * 10f)) * 0.08f;

        // un paso cada vez que vuelve al suelo
        int landed = (int)(walkTime * 10f / Mathf.PI);
        if (landed > steps && position.x != transform.position.x)
            Sound.Play(Sound.Effect.Step);
        steps = landed;

        transform.position = position;

        // se balancea al andar y respira cuando está quieto
        transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(walkTime * 10f) * Sway);
        float breath = 1f;
        if (direction == 0f)
            breath += BreathSize * Mathf.Sin(Time.time * 2f * Mathf.PI / BreathTime);
        transform.localScale = new Vector3(baseScale.x, baseScale.y * breath, baseScale.z);
    }

    // Lo pone en otra x, por ejemplo al entrar en una sala por una puerta
    public void MoveTo(float x)
    {
        Vector3 position = transform.position;
        position.x = x;
        transform.position = position;
    }

    // girar hacia x
    public void Face(float x)
    {
        sprite.flipX = x > transform.position.x;
    }
}