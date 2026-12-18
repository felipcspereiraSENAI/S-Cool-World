using UnityEngine;
using UnityEngine.EventSystems;

public class BotaoZoom : MonoBehaviour, ISelectHandler, IDeselectHandler, ISubmitHandler
{
    [Header("Zoom")]
    [SerializeField] private float escalaSelecionado = 1.15f;
    [SerializeField] private float velocidade = 10f;

    [Header("Áudio")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip somNavegar;
    [SerializeField] private AudioClip somConfirmar;

    private Vector3 escalaOriginal;
    private Vector3 escalaAlvo;
    private bool ignorarPrimeiroSom = true;

    private void Awake()
    {
        escalaOriginal = transform.localScale;
        escalaAlvo = escalaOriginal;
    }

    private void Start()
    {
        // Evita tocar o som quando o primeiro botão é selecionado automaticamente ao abrir o menu
        ignorarPrimeiroSom = false;
    }

    private void Update()
    {
        transform.localScale = Vector3.Lerp(
            transform.localScale,
            escalaAlvo,
            Time.unscaledDeltaTime * velocidade
        );
    }

    public void OnSelect(BaseEventData eventData)
    {
        escalaAlvo = escalaOriginal * escalaSelecionado;

        if (!ignorarPrimeiroSom && audioSource != null && somNavegar != null)
        {
            audioSource.PlayOneShot(somNavegar);
        }
    }

    public void OnDeselect(BaseEventData eventData)
    {
        escalaAlvo = escalaOriginal;
    }

    public void OnSubmit(BaseEventData eventData)
    {
        if (audioSource != null && somConfirmar != null)
        {
            audioSource.PlayOneShot(somConfirmar);
        }
    }

    private void OnDisable()
    {
        transform.localScale = escalaOriginal;
        escalaAlvo = escalaOriginal;
    }
}