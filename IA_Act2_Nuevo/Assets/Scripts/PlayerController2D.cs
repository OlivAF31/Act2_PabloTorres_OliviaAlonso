using UnityEngine;
using System.Collections;

public class Player2DController : MonoBehaviour
{
    public float speed = 6f;

    public Transform puntoAtaque;
    public float radioAtaque = 0.5f;
    public LayerMask capaEnemigo;
    public float dañoAtaque = 5f;

    private SpriteRenderer spriteRenderer;

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
    }

    private void Update()
    {
        float horizontal = Input.GetAxisRaw("Horizontal");

        transform.position = transform.position + new Vector3(horizontal * speed * Time.deltaTime, 0, 0);

        if (horizontal > 0)
        {
            transform.localScale = new Vector3(1, 1, 1);
        }
        else if (horizontal < 0)
        {
            transform.localScale = new Vector3(-1, 1, 1);
        }

        if (Input.GetButtonDown("Fire1") || Input.GetKeyDown(KeyCode.Space))
        {
            Debug.Log("Jugador intenta atacar");

            Collider2D[] enemigos = Physics2D.OverlapCircleAll(
                puntoAtaque.position,
                radioAtaque,
                capaEnemigo
            );

            foreach (Collider2D enemigo in enemigos)
            {
                Debug.Log("Impacto detectado contra: " + enemigo.name);

                BossController boss = enemigo.GetComponent<BossController>();

                if (boss != null)
                {
                    Debug.Log("Encontrado script del Boss en: " + enemigo.name);

                    boss.RecibirDaño(dañoAtaque);
                }
                else
                {
                    Debug.Log("El objeto " + enemigo.name + " no tiene el script BossController");
                }
            }
        }
    }

    public void RecibirDaño()
    {
        StopAllCoroutines();
        StartCoroutine(FlashRojo());
    }

    private IEnumerator FlashRojo()
    {
        spriteRenderer.color = Color.red;

        yield return new WaitForSeconds(1f);

        spriteRenderer.color = Color.white;
    }
}