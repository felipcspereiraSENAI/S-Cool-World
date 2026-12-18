using UnityEngine;
using UnityEngine.InputSystem;

public class Movimento : MonoBehaviour
{
    private Vector2 inputMovimento;
    private Vector3 movimento;
    private CharacterController character;
    [SerializeField] private Transform cameraTransform;
    [SerializeField] private float velocidade = 5f;
    [SerializeField] private float velocidadeRotacao = 10f;
    [Header("Pulo")]
    [SerializeField] private float alturaPulo = 2f;
    private float velocidadeVertical = -10f;
    private bool pediuPulo = false;
    private Vector3 movimentoFinal;

    void Start()
    {
        character = GetComponent<CharacterController>();
    }
    public void OnMove(InputValue value)
    {
        inputMovimento = value.Get<Vector2>();
        //Debug.Log("tecla pressionada: " + inputMovimento);
    }
    public void OnRun(InputValue value)
    {
        velocidade = value.isPressed ? 10f : 5f;
    }
    public void OnJump(InputValue value)
    {
        if (value.isPressed)
        {
            pediuPulo = true;
        }

        Debug.Log("Pediu pulo: " + pediuPulo);
    }

    void Update()
    {
        // Direção da câmera
        Vector3 frente = cameraTransform.forward;
        Vector3 direita = cameraTransform.right;

        // Ignora a inclinação vertical da câmera
        frente.y = 0;
        direita.y = 0;

        frente.Normalize();
        direita.Normalize();

        // Calcula a direção do movimento
        movimento = frente * inputMovimento.y +
                    direita * inputMovimento.x;

        movimento = Vector3.ClampMagnitude(movimento, 1f);

        // Movimenta o personagem
        

        // Rotaciona o personagem
        if (movimento.sqrMagnitude > 0.01f)
        {
            Quaternion rotacaoAlvo = Quaternion.LookRotation(movimento);

            transform.rotation = Quaternion.Slerp(
                transform.rotation,
                rotacaoAlvo,
                velocidadeRotacao * Time.deltaTime
            );
        }
        // Verifica se está no chão
        if (character.isGrounded)
        {
            if (velocidadeVertical < 0)
            {
                velocidadeVertical = -2f;
            }

            // Executa o pulo
            if (pediuPulo)
            {
                velocidadeVertical = Mathf.Sqrt(alturaPulo * -2f * Physics.gravity.y);
                //character.Move(Vector3.up * velocidadeVertical * Time.deltaTime);
                Debug.Log("tentou pular: " + velocidadeVertical);
            }
            else
            {
                velocidadeVertical = -2f;
            }
        }

        // Reseta o pedido de pulo
        pediuPulo = false;

        // Aplica gravidade
        velocidadeVertical += Physics.gravity.y * Time.deltaTime;

        // Movimento horizontal e vertical
        movimentoFinal = movimento;



        movimentoFinal.y = velocidadeVertical;

        character.Move(movimentoFinal * Time.deltaTime * velocidade);


    }
}


