using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;


public abstract class BossCondition
{
    public abstract bool Test(BossController boss);
}

public abstract class BossAction
{
    public abstract void Execute(BossController boss);
}

public class BossTransition
{
    public BossCondition condicion;
    public BossState estadoObjetivo;
    public List<BossAction> accionesTransicion = new List<BossAction>();

    public bool IsTriggered(BossController boss)
    {
        return condicion.Test(boss);
    }
}

public class BossState
{
    public string nombreEstado;
    public List<BossAction> accionesEstado = new List<BossAction>();
    public List<BossAction> accionesEntrada = new List<BossAction>();
    public List<BossAction> accionesSalida = new List<BossAction>();
    public List<BossTransition> transiciones = new List<BossTransition>();

    public BossState(string nombre)
    {
        nombreEstado = nombre;
    }
}

public class CondicionMuerte : BossCondition
{
    public override bool Test(BossController boss)
    {
        return boss.vidaActual <= 0;
    }
}

public class CondicionMitadVida : BossCondition
{
    public override bool Test(BossController boss)
    {
        return !boss.enFaseDos && boss.vidaActual <= boss.vidaMaxima / 2f;
    }
}

public class CondicionEnRangoMelee : BossCondition
{
    public override bool Test(BossController boss)
    {
        if (boss.jugador == null || boss.tiempoAtaqueActual > Time.time)
        {
            return false;
        }

        return Vector2.Distance(boss.transform.position, boss.jugador.position) <= boss.distanciaMelee;
    }
}

public class CondicionDecidirDash : BossCondition
{
    public override bool Test(BossController boss)
    {
        if (boss.jugador == null || boss.tiempoAtaqueActual > Time.time)
        {
            return false;
        }

        float distancia = Vector2.Distance(boss.transform.position, boss.jugador.position);
        return distancia > boss.distanciaMelee && Random.value < 0.02f;
    }
}

public class CondicionDecidirArea : BossCondition
{
    public override bool Test(BossController boss)
    {
        if (!boss.enFaseDos || boss.tiempoAtaqueActual > Time.time)
        {
            return false;
        }

        return Random.value < 0.01f;
    }
}

public class CondicionAtaqueCompletado : BossCondition
{
    private float duracionRequerida;

    public CondicionAtaqueCompletado(float duracion)
    {
        duracionRequerida = duracion;
    }

    public override bool Test(BossController boss)
    {
        return boss.timerEstadoInterno >= duracionRequerida;
    }
}

public class CondicionDashCompletado : BossCondition
{
    public override bool Test(BossController boss)
    {
        return Vector2.Distance(boss.transform.position, boss.posicionObjetivoDash) < 0.3f || boss.timerEstadoInterno > 1f;
    }
}

public class CondicionEsquivaReactiva : BossCondition
{
    private float cooldownEsquiva = 1.5f;
    private float ultimaEsquiva = -10f;

    public override bool Test(BossController boss)
    {
        if (boss.jugador == null)
        {
            return false;
        }

        if (Time.time < ultimaEsquiva + cooldownEsquiva)
        {
            return false;
        }

        float distancia = Vector2.Distance(
            boss.transform.position,
            boss.jugador.position
        );

        if (distancia > boss.distanciaReaccion)
        {
            return false;
        }

        bool jugadorAtacando =
            Input.GetButtonDown("Fire1") ||
            Input.GetKeyDown(KeyCode.Space);

        if (jugadorAtacando)
        {
            boss.direccionEsquiva =
                (boss.transform.position - boss.jugador.position).normalized;

            boss.direccionEsquiva.y = 0f;

            ultimaEsquiva = Time.time;

            return true;
        }

        return false;
    }
}

public class AccionPerseguir : BossAction
{
    public override void Execute(BossController boss)
    {
        if (boss.jugador == null)
        {
            return;
        }

        float direccionX = 1f;

        if (boss.jugador.position.x <= boss.transform.position.x)
        {
            direccionX = -1f;
        }

        boss.transform.localScale = new Vector3(
            direccionX * boss.escalaOriginal.x,
            boss.escalaOriginal.y,
            boss.escalaOriginal.z
        );

        float distancia = Mathf.Abs(
            boss.jugador.position.x - boss.transform.position.x
        );

        float distanciaMinima = 1.5f;

        if (distancia > distanciaMinima)
        {
            float objetivoX =
                boss.jugador.position.x -
                (distanciaMinima * direccionX);

            Vector2 posicionObjetivo = new Vector2(
                objetivoX,
                boss.rb.position.y
            );

            Vector2 nuevaPosicion = Vector2.MoveTowards(
                boss.rb.position,
                posicionObjetivo,
                boss.velocidadActual * Time.deltaTime
            );

            boss.rb.MovePosition(nuevaPosicion);
        }
    }
}
public class AccionDescanso : BossAction
{
    public override void Execute(BossController boss)
    {
        boss.timerEstadoInterno += Time.deltaTime;
        boss.rb.linearVelocity = Vector2.zero;
        boss.spriteRenderer.color = Color.blue;
    }
}

public class AccionMelee : BossAction
{
    public override void Execute(BossController boss)
    {
        boss.timerEstadoInterno += Time.deltaTime;
        boss.spriteRenderer.color = new Color(0f, 1f, 1f);
        boss.rb.linearVelocity = Vector2.zero;

        if (boss.timerEstadoInterno >= 0.5f)
        {
            Debug.Log("Ejecutando ataque cuerpo a cuerpo de garras");

            Player2DController player = boss.jugador.GetComponent<Player2DController>();

            if (player != null)
            {
                player.RecibirDaño();
            }

            boss.tiempoAtaqueActual = Time.time + boss.cooldownAtaque;

            boss.RestaurarColorBase();
        }
    }
}

public class AccionDash : BossAction
{
    public override void Execute(BossController boss)
    {
        if (boss.timerEstadoInterno == 0f && boss.jugador != null)
        {
            Debug.Log("Boss fijando objetivo de embestida en: " + boss.jugador.position.x);


            boss.posicionObjetivoDash = boss.jugador.position;
            boss.posicionObjetivoDash.y = boss.transform.position.y;
        }

        boss.timerEstadoInterno += Time.deltaTime;

        boss.spriteRenderer.color = new Color(1f, 0f, 1f);

        Vector2 nuevaPos = Vector2.MoveTowards(
            boss.rb.position,
            boss.posicionObjetivoDash,
            (boss.velocidadActual * 3f) * Time.deltaTime
        );

        boss.rb.MovePosition(nuevaPos);

        if (Vector2.Distance(boss.rb.position, boss.posicionObjetivoDash) < 0.3f)
        {
            boss.tiempoAtaqueActual = Time.time + boss.cooldownAtaque;

            boss.RestaurarColorBase();
        }
    }
}

public class AccionArea : BossAction
{
    public override void Execute(BossController boss)
    {
        boss.timerEstadoInterno += Time.deltaTime;
        boss.rb.linearVelocity = Vector2.zero;
        boss.spriteRenderer.color = new Color(1f, 0.6f, 0f);

        if (boss.timerEstadoInterno >= 1.2f)
        {
            Debug.Log("Impacto de golpe de area ejecutado");

            Player2DController player = boss.jugador.GetComponent<Player2DController>();

            if (player != null)
            {
                player.RecibirDaño();
            }

            boss.tiempoAtaqueActual = Time.time + boss.cooldownAtaque;

            boss.RestaurarColorBase();
        }
    }
}

public class AccionEsquiva : BossAction
{
    public override void Execute(BossController boss)
    {
        boss.timerEstadoInterno += Time.deltaTime;

        boss.spriteRenderer.color = new Color(0f, 1f, 0.3f);

        Vector2 direccion = new Vector2(
            boss.direccionEsquiva.x,
            boss.direccionEsquiva.y
        );

        Vector2 posicionEvasiva =
            boss.rb.position +
            direccion *
            (boss.velocidadActual * 2.5f) *
            Time.deltaTime;

        boss.rb.MovePosition(posicionEvasiva);
    }
}

public class AccionCambioFase : BossAction
{
    public override void Execute(BossController boss)
    {
        boss.timerEstadoInterno += Time.deltaTime;
        boss.rb.linearVelocity = Vector2.zero;
        boss.spriteRenderer.color = Color.red;

        if (boss.timerEstadoInterno >= 2.0f)
        {
            Debug.Log("Cambio completado. Entrando en Fase 2");

            boss.enFaseDos = true;
            boss.velocidadActual = boss.velocidadBase * 1.5f;
            boss.cooldownAtaque = 1.0f;

            boss.RestaurarColorBase();
        }
    }
}
public class AccionDetenerMovimiento : BossAction
{
    public override void Execute(BossController boss)
    {
        boss.rb.linearVelocity = Vector2.zero;
        boss.RestaurarColorBase();
    }
}

public class AccionDerrotaVisual : BossAction
{
    public override void Execute(BossController boss)
    {
        Debug.Log("Boss ha sido derrotado por completo");

        boss.rb.linearVelocity = Vector2.zero;
        boss.rb.bodyType = RigidbodyType2D.Kinematic;

        boss.spriteRenderer.color = Color.gray;

        boss.transform.localScale = new Vector3(
            boss.escalaOriginal.x,
            -boss.escalaOriginal.y,
            boss.escalaOriginal.z
        );
    }
}

[RequireComponent(typeof(Rigidbody2D))]
public class BossController : MonoBehaviour
{
    private NodoBT raizArbol;
    public Transform jugador;
    public Slider sliderVida;

    public SpriteRenderer spriteRenderer;
    public Rigidbody2D rb;

    public float vidaMaxima = 100f;
    public float vidaActual;
    public float velocidadBase = 3f;
    public float velocidadActual;
    public bool enFaseDos = false;

    
    public float distanciaMelee = 2f;
    public float distanciaReaccion = 3f;
    public float radioAtaqueArea = 4f;
    public float cooldownAtaque = 2f;
    public float tiempoAtaqueActual = 0f;

    public BossState estadoActual;

    private BossState descanso;
    private BossState persecucion;
    private BossState ataqueMelee;
    private BossState ataqueDash;
    private BossState ataqueArea;
    private BossState esquivaReactiva;
    private BossState cambioFase;
    private BossState derrotado;

    public Vector3 posicionObjetivoDash;
    public Vector3 direccionEsquiva;
    public float timerEstadoInterno = 0f;
    public Vector3 escalaOriginal;

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        rb = GetComponent<Rigidbody2D>();

        escalaOriginal = transform.localScale;

        rb.gravityScale = 0f;
        rb.freezeRotation = true;

        vidaActual = vidaMaxima;
        velocidadActual = velocidadBase;

        if (sliderVida != null)
        {
            sliderVida.maxValue = vidaMaxima;
            sliderVida.value = vidaActual;

            Debug.Log("Slider inicializado correctamente con: " + vidaMaxima);
        }

        ConstruirMaquinaEstados();
        ConstruirArbolBT();
    }

    private void Update()
{
    
    if (estadoActual == derrotado)
    {
        spriteRenderer.color = Color.gray;
        return;
    }

    if (vidaActual <= 0)
    {
        
        BossTransition transicionMuerte = new BossTransition { estadoObjetivo = derrotado };
        AplicarTransicion(transicionMuerte);
        return;
    }

   
    if (raizArbol != null)
    {
        NodeState resultadoBT = raizArbol.Ejecutar(this);
        
       
        if (resultadoBT == NodeState.Running) return; 
    }

    
    foreach (BossAction accion in estadoActual.accionesEstado)
    {
        accion.Execute(this);
    }

    BossTransition transicionDisparada = null;
    foreach (BossTransition transicion in estadoActual.transiciones)
    {
        if (transicion.IsTriggered(this))
        {
            transicionDisparada = transicion;
            break;
        }
    }

    if (transicionDisparada != null)
    {
        AplicarTransicion(transicionDisparada);
    }
}
    private void AplicarTransicion(BossTransition transicion)
    {
        foreach (BossAction accion in estadoActual.accionesSalida)
        {
            accion.Execute(this);
        }

        foreach (BossAction accion in transicion.accionesTransicion)
        {
            accion.Execute(this);
        }

        estadoActual = transicion.estadoObjetivo;

        timerEstadoInterno = 0f;

        Debug.Log("Cambiando al estado: " + estadoActual.nombreEstado);

        foreach (BossAction accion in estadoActual.accionesEntrada)
        {
            accion.Execute(this);
        }

        if (estadoActual == derrotado)
        {
            spriteRenderer.color = Color.gray;
            rb.linearVelocity = Vector2.zero;
            rb.bodyType = RigidbodyType2D.Kinematic;
            transform.localScale = new Vector3( escalaOriginal.x, -escalaOriginal.y, escalaOriginal.z);
        }

    }

    public void RecibirDaño(float daño)
    {
        vidaActual = vidaActual - daño;

        if (vidaActual < 0)
        {
            vidaActual = 0;
        }

        spriteRenderer.color = Color.white;

        Debug.Log("Boss recibe " + daño + " de daño. Vida restante: " + vidaActual);

        if (sliderVida != null)
        {
            sliderVida.value = vidaActual;
            Debug.Log("Actualizando slider. Nuevo valor: " + sliderVida.value);
        }
    }

    public void RestaurarColorBase()
    {
        if (enFaseDos)
        {
            spriteRenderer.color = Color.red;
        }
        else
        {
            spriteRenderer.color = Color.white;
        }
    }

    private void ConstruirMaquinaEstados()
    {
        descanso = new BossState("Descanso");
        persecucion = new BossState("Persecucion");
        ataqueMelee = new BossState("Ataque Melee");
        ataqueDash = new BossState("Ataque Dash (Embestida)");
        ataqueArea = new BossState("Ataque Area (Slam)");
        esquivaReactiva = new BossState("Esquiva Reactiva");
        cambioFase = new BossState("Cambio de Fase");
        derrotado = new BossState("Derrotado");

        persecucion.accionesEntrada.Add(new AccionDetenerMovimiento());

        persecucion.accionesEstado.Add(new AccionPerseguir());
        descanso.accionesEstado.Add(new AccionDescanso());
        ataqueMelee.accionesEstado.Add(new AccionMelee());
        ataqueDash.accionesEstado.Add(new AccionDash());
        ataqueArea.accionesEstado.Add(new AccionArea());
        esquivaReactiva.accionesEstado.Add(new AccionEsquiva());

        cambioFase.accionesEstado.Add(new AccionCambioFase());
        cambioFase.accionesEntrada.Add(new AccionDetenerMovimiento());

        derrotado.accionesEntrada.Add(new AccionDerrotaVisual());
        derrotado.accionesEstado.Add(new AccionDerrotaVisual());

        ataqueMelee.accionesSalida.Add(new AccionSalidaVisual());
        ataqueDash.accionesSalida.Add(new AccionSalidaVisual());

        CondicionMuerte condMuerte = new CondicionMuerte();

        BossTransition transicionMuerte = new BossTransition
        {
            condicion = condMuerte,
            estadoObjetivo = derrotado
        };

        persecucion.transiciones.Add(transicionMuerte);
        ataqueMelee.transiciones.Add(transicionMuerte);
        ataqueDash.transiciones.Add(transicionMuerte);
        ataqueArea.transiciones.Add(transicionMuerte);
        esquivaReactiva.transiciones.Add(transicionMuerte);

        CondicionEsquivaReactiva condEsquiva = new CondicionEsquivaReactiva();

        BossTransition transicionEsquiva = new BossTransition
        {
            condicion = condEsquiva,
            estadoObjetivo = esquivaReactiva
        };

        persecucion.transiciones.Add(transicionEsquiva);

        ataqueMelee.transiciones.Add(transicionEsquiva);
        ataqueDash.transiciones.Add(transicionEsquiva);
        ataqueArea.transiciones.Add(transicionEsquiva);

        persecucion.transiciones.Add(transicionEsquiva);

        CondicionMitadVida condFase = new CondicionMitadVida();

        BossTransition transicionFase = new BossTransition
        {
            condicion = condFase,
            estadoObjetivo = cambioFase
        };

        persecucion.transiciones.Add(transicionFase);
        ataqueMelee.transiciones.Add(transicionFase);
        ataqueDash.transiciones.Add(transicionFase);

        persecucion.transiciones.Add(new BossTransition
        {
            condicion = new CondicionEnRangoMelee(),
            estadoObjetivo = ataqueMelee
        });

        persecucion.transiciones.Add(new BossTransition
        {
            condicion = new CondicionDecidirDash(),
            estadoObjetivo = ataqueDash
        });

        persecucion.transiciones.Add(new BossTransition
        {
            condicion = new CondicionDecidirArea(),
            estadoObjetivo = ataqueArea
        });

        ataqueMelee.transiciones.Add(new BossTransition
        {
            condicion = new CondicionAtaqueCompletado(0.5f),
            estadoObjetivo = descanso
        });

        ataqueDash.transiciones.Add(new BossTransition
        {
            condicion = new CondicionDashCompletado(),
            estadoObjetivo = persecucion
        });

        ataqueArea.transiciones.Add(new BossTransition
        {
            condicion = new CondicionAtaqueCompletado(1.2f),
            estadoObjetivo = persecucion
        });

        esquivaReactiva.transiciones.Add(new BossTransition
        {
            condicion = new CondicionAtaqueCompletado(0.25f),
            estadoObjetivo = persecucion
        });

        cambioFase.transiciones.Add(new BossTransition
        {
            condicion = new CondicionAtaqueCompletado(2.0f),
            estadoObjetivo = persecucion
        });

        descanso.transiciones.Add(new BossTransition
        {
            condicion = new CondicionAtaqueCompletado(1.0f),
            estadoObjetivo = persecucion
        });

        estadoActual = persecucion;
    }

  private void ConstruirArbolBT()
{
    SelectorBT raiz = new SelectorBT();
    SecuenciaBT secuenciaCombate = new SecuenciaBT();
    secuenciaCombate.hijos.Add(new TareaAreaBT());
    
    
    secuenciaCombate.hijos.Add(new DecoradorCooldown(new TareaDashBT()));
    secuenciaCombate.hijos.Add(new TareaMeleeBT());

    
    SelectorBT selectorMovimiento = new SelectorBT();
    selectorMovimiento.hijos.Add(secuenciaCombate);
    selectorMovimiento.hijos.Add(new TareaPerseguirBT());

    raiz.hijos.Add(selectorMovimiento);
    raizArbol = raiz;
}

    public class AccionSalidaVisual : BossAction
    {
        public override void Execute(BossController boss)
        {
            boss.spriteRenderer.color = Color.white;
        }
    }
//Arbol de comportamiento
    

    public enum NodeState { Success, Failure, Running }

public abstract class NodoBT
{
    public abstract NodeState Ejecutar(BossController boss);
}


public class SelectorBT : NodoBT
{
    public List<NodoBT> hijos = new List<NodoBT>();
    public override NodeState Ejecutar(BossController boss)
    {
        foreach (NodoBT hijo in hijos)
        {
            NodeState estado = hijo.Ejecutar(boss);
            if (estado != NodeState.Failure) return estado;
        }
        return NodeState.Failure;
    }
}

public class SecuenciaBT : NodoBT
{
    public List<NodoBT> hijos = new List<NodoBT>();
    public override NodeState Ejecutar(BossController boss)
    {
        foreach (NodoBT hijo in hijos)
        {
            NodeState estado = hijo.Ejecutar(boss);
            if (estado != NodeState.Success) return estado;
        }
        return NodeState.Success;
    }
}


public abstract class Decorator : NodoBT
{
    protected NodoBT hijo;
    public Decorator(NodoBT nodoHijo) { hijo = nodoHijo; }
}

public class DecoradorCooldown : Decorator
{
    private float cooldown = 2f;
    private float ultimoUso = -10f;
    public DecoradorCooldown(NodoBT hijo) : base(hijo) { }
    
    public override NodeState Ejecutar(BossController boss)
    {
        if (Time.time < ultimoUso + cooldown) return NodeState.Failure;
        NodeState estado = hijo.Ejecutar(boss);
        if (estado == NodeState.Success) ultimoUso = Time.time;
        return estado;
    }
}


public class TareaDashBT : NodoBT
{
    public override NodeState Ejecutar(BossController boss)
    {
       
        float distancia = Vector2.Distance(boss.transform.position, boss.jugador.position);
        
        if (boss.tiempoAtaqueActual <= Time.time && distancia > boss.distanciaMelee)
        {
            
            boss.posicionObjetivoDash = boss.jugador.position;
            
            return NodeState.Success; 
        }
        return NodeState.Failure;
    }
}


public class TareaMeleeBT : NodoBT
{
    public override NodeState Ejecutar(BossController boss)
    {
        float distancia = Vector2.Distance(boss.transform.position, boss.jugador.position);
        
        if (distancia <= boss.distanciaMelee && boss.tiempoAtaqueActual <= Time.time)
        {
            
            return NodeState.Success;
        }
        return NodeState.Failure;
    }
}

public class TareaAreaBT : NodoBT
{
    public override NodeState Ejecutar(BossController boss)
    {
        if (boss.enFaseDos && boss.tiempoAtaqueActual <= Time.time)
        {
           
            float distancia = Vector2.Distance(boss.transform.position, boss.jugador.position);
            if (distancia < boss.radioAtaqueArea) return NodeState.Success;
        }
        return NodeState.Failure;
    }
}

public class TareaPerseguirBT : NodoBT
{
    public override NodeState Ejecutar(BossController boss)
    {
        
        if (boss.tiempoAtaqueActual <= Time.time)
        {
            
            return NodeState.Success;
        }
        return NodeState.Failure;
    }
}
}