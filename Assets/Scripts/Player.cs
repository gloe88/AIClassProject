using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections;

public class Player : MonoBehaviour
{
    public static Player player;
    [SerializeField] float spd;
    [SerializeField] float weighDown; //so linear damping can be added w/o ruining gravity
    [SerializeField] float stamina;
    [SerializeField] float dashSpd;
    [SerializeField] float dashDrain;
    [SerializeField] float dashRegain;

    Rigidbody rb;
    public Transform model {get; private set;}

    InputAction move;
    InputAction dash;
    Animator anim;
    Vector3 facingPos;
    public Material mat;

    float maxStamina;
    float baseSpd;

    bool invincible = false;

    void Awake()
    {
        if (player != null && player != this) Destroy(gameObject);
        player = this;
    }

    void Start()
    {
        maxStamina = stamina;
        baseSpd = spd;
        InputActionAsset input = GetComponent<PlayerInput>().actions;
        move = input.FindAction("Move");
        dash = input.FindAction("Sprint");

        rb = GetComponent<Rigidbody>();

        model = transform.GetChild(0);
        anim = model.gameObject.GetComponent<Animator>();

        facingPos = transform.forward;
    }

    void Update()
    {
        if (!anim.GetBool("Dying"))
        {
            if (stamina <= maxStamina && !dash.IsPressed()) stamina += dashRegain;
            if (stamina <= 0 || !dash.IsPressed()) 
            {
                spd = baseSpd;
                if (!invincible) mat.color = new Color(1,1,1,1);
            }
            else if (dash.IsPressed() && stamina >= 0) 
            {
                stamina -= dashDrain;
                spd = dashSpd;
                if (!invincible) mat.color = new Color(0,1,0,1);
            }

            Vector3 distance = RoomControl.curRoom.position - transform.position;
            if (distance.x > 11)
            {
                RoomControl.NextRoom.Invoke(1);
            }
            else if (distance.x < -11)
            {
                RoomControl.NextRoom.Invoke(-1);
            } 
        }
        
    }

    void FixedUpdate()
    {
        if (!anim.GetBool("Dying")) Move();
    }


    void Move()
    {
        Vector2 moveVal = move.ReadValue<Vector2>();

        if (moveVal.x != 0 && moveVal.x != 1)
        {
            if (Mathf.Abs(moveVal.x) < 0.5f) moveVal.x = 0;
            else
            {
                if (moveVal.x > 0) moveVal.x = 1;
                else moveVal.x = -1;
            }
        }
        if (moveVal.y != 0 && moveVal.y != 1)
        {
            if (Mathf.Abs(moveVal.y) < 0.5f) moveVal.y = 0;
            else
            {
                if (moveVal.y > 0) moveVal.y = 1;
                else moveVal.y = -1;
            }
        }

        Vector3 movePos = (moveVal.x * transform.right) + (moveVal.y * transform.forward);
        movePos.y = 0;

        rb.AddForce(movePos * spd);

        if (rb.linearVelocity.y <= 1) rb.AddForce(Physics.gravity * weighDown, ForceMode.Acceleration);

        if (moveVal != Vector2.zero) 
        {
            facingPos = movePos;
            anim.SetBool("Running", true);
        }
        else anim.SetBool("Running", false);

        model.LookAt(transform.position + facingPos * 3f);
    }

    void OnCollisionEnter(Collision col)
    {
        if (col.gameObject.CompareTag("Enemy")) StartCoroutine(Die());
    }

    IEnumerator Die()
    {
        if (GameManager.Manager.artifacts.Count > 0) GameManager.Manager.LoseArtifact();
        Physics.IgnoreLayerCollision(7, 8, true); //Player layer and enemy layer
        anim.SetBool("Dying", true);
        anim.Play("die");
        yield return new WaitForSeconds(1);
        anim.SetBool("Dying", false);
        StartCoroutine(Respawn());
    }
    IEnumerator Respawn()
    {
        invincible = true;
        transform.position = GameObject.Find("PlayerSpawn").transform.position;
        mat.color = new Color(0, 0, 1, 1f);
        yield return new WaitForSeconds(3);
        mat.color = new Color(1, 1, 1, 1);
        Physics.IgnoreLayerCollision(7, 8, false);
        invincible = false;
    }
}
