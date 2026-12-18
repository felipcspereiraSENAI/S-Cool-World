using UnityEngine;
using UnityEngine.InputSystem;

public class MovimentoBasico : MonoBehaviour
{
    private CharacterController player;
    private Animator animator;
    private Vector2 inputMovimento;
    private Vector3 movimento;
    private bool pediuPulo;

    [Header("Configurações")]
    [SerializeField] private float velocidadeMovimento = 5f;
    [SerializeField] private float alturaPulo = 2f;
    private float velocidadeVertical;
    private Vector3 movimentoFinal;

    public void Start()
    {
        player = GetComponent<CharacterController>();
        animator = GetComponent<Animator>();
    }

    public void OnWalk(InputValue value)
    {
        inputMovimento = value.Get<Vector2>();
    }

    public void OnLowKick(InputValue value)
    {
        if (value.isPressed)
        {
            animator.SetTrigger("kicking");
        }
    }

    public void OnJump(InputValue value)
    {
        if (value.isPressed)
        {
            pediuPulo = true;
        }
    }

    public void Update()
    {
        // 1. Controle de chão e pulo
        if (player.isGrounded && velocidadeVertical < 0f)
        {
            velocidadeVertical = -5f;
        }

        if (pediuPulo && player.isGrounded)
        {
            velocidadeVertical = Mathf.Sqrt(alturaPulo * -2f * Physics.gravity.y);
            animator.SetTrigger("jump"); // Dispara a animação de pulo
        }
        else
        {
            animator.ResetTrigger("jump");
        }
        pediuPulo = false;

        // 2. Acumula a gravidade continuamente
        velocidadeVertical += Physics.gravity.y * Time.deltaTime;

        // 3. Calcula a direção horizontal e controla rotação + animação de caminhada
        movimento.Set(inputMovimento.x, 0f, inputMovimento.y);

        if (movimento != Vector3.zero)
        {
            animator.SetBool("isWalking", true);
            transform.forward = Vector3.Slerp(transform.forward, movimento, Time.deltaTime * 5f);
        }
        else
        {
            animator.SetBool("isWalking", false);
        }

        // 4. Combina horizontal + vertical e executa o movimento
        movimentoFinal = movimento * velocidadeMovimento;
        movimentoFinal.y = velocidadeVertical * 2f;
        player.Move(movimentoFinal * Time.deltaTime);

        // 5. Atualiza o Animator com o estado real do chão (após o Move)
        animator.SetBool("isGrounded", player.isGrounded);
        
    }
}