using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections;

public class Player : MonoBehaviour
{
    public static Player player;
    [SerializeField] float spd;
    [SerializeField] float weighDown; //so linear damping can be added w/o ruining gravity
    Rigidbody rb;
    public Transform model {get; private set;}

    InputAction move;
    Animator anim;
    Vector3 facingPos;
    public Material mat;

    void Awake()
    {
        if (player != null && player != this) Destroy(gameObject);
        player = this;
    }

    void Start()
    {
        InputActionAsset input = GetComponent<PlayerInput>().actions;
        move = input.FindAction("Move");

        rb = GetComponent<Rigidbody>();

        model = transform.GetChild(0);
        anim = model.gameObject.GetComponent<Animator>();

        facingPos = transform.forward;
    }

    void Update()
    {
        if (!anim.GetBool("Dying"))
        {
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
        if (col.gameObject.CompareTag("Enemy")) 
        {
            StartCoroutine(Respawn());
            Debug.Log(Physics.GetIgnoreLayerCollision(7, 8));
        }
    }

    IEnumerator Respawn()
    {
        Physics.IgnoreLayerCollision(7, 8, true); //Player layer and enemy layer
        anim.SetBool("Dying", true);
        anim.Play("die");
        // anim.SetBool("Dying", true);
        yield return new WaitForSeconds(2);
        // anim.SetBool("Dying", false);
        anim.SetBool("Dying", false);
        transform.position = GameObject.Find("PlayerSpawn").transform.position;
        mat.color = new Color(1, 1, 1, 0.5f);
        yield return new WaitForSeconds(2);
        mat.color = new Color(1, 1, 1, 1);
        Physics.IgnoreLayerCollision(7, 8, false);
    }
}
