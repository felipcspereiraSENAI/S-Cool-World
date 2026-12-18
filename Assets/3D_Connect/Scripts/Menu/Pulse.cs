using UnityEngine;

public class Pulse : MonoBehaviour
{
    [SerializeField] private float escalaPulse = 1.05f;
    [SerializeField] private float velocidade = 2f;

    private Vector3 escalaOriginal;

    private void Awake()
    {
        escalaOriginal = transform.localScale;
    }

    private void Update()
    {
        // Vai de 0 a 1 e volta de 1 a 0 continuamente
        float t = Mathf.PingPong(Time.unscaledTime * velocidade, 1f);

        // Suaviza a entrada e saída do pulso
        float tSuave = Mathf.SmoothStep(0f, 1f, t);

        Vector3 escalaMaxima = escalaOriginal * escalaPulse;
        transform.localScale = Vector3.LerpUnclamped(escalaOriginal, escalaMaxima, tSuave);
    }
}