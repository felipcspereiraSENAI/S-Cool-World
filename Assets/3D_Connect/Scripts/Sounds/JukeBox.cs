using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(AudioSource))]
public class Jukebox : MonoBehaviour
{
    [Header("Configurações de Áudio")]
    public AudioClip[] playlist; // Lista de músicas da Jukebox
    private AudioSource audioSource;
    private int musicaAtualIndex = 0;

    [Header("Controle de Interação")]
    public string tagDoJogador = "Player"; // Tag do objeto do seu personagem
    private bool jogadorPerto = false;
    private bool estaPausado = false;

    void Start()
    {
        audioSource = GetComponent<AudioSource>();

        // Começa tocando a primeira música se a lista não estiver vazia
        if (playlist.Length > 0)
        {
            TocarMusica(musicaAtualIndex);
        }
    }

    void Update()
    {
        // Só permite interação se o jogador estiver dentro da área (Trigger)
        if (jogadorPerto)
        {
            // Tecla E: Troca para a próxima música
            if (Keyboard.current.eKey.wasPressedThisFrame)
            {
                ProximaMusica();
            }

            // Tecla F: Pausa ou despausa a música atual
            if (Keyboard.current.fKey.wasPressedThisFrame)
            {
                AlternarPause();
            }
        }

        // Opcional: Passa automaticamente para a próxima música quando a atual acabar
        if (!audioSource.isPlaying && !estaPausado && playlist.Length > 0)
        {
            ProximaMusica();
        }
    }

    public void ProximaMusica()
    {
        if (playlist.Length == 0) return;

        // Avança o índice e volta para o 0 se chegar ao fim da lista
        musicaAtualIndex = (musicaAtualIndex + 1) % playlist.Length;
        TocarMusica(musicaAtualIndex);
    }

    private void TocarMusica(int index)
    {
        estaPausado = false;
        audioSource.clip = playlist[index];
        audioSource.Play();
        Debug.Log("Tocando agora: " + playlist[index].name);
    }

    public void AlternarPause()
    {
        if (audioSource.isPlaying)
        {
            audioSource.Pause();
            estaPausado = true;
            Debug.Log("Jukebox Pausada");
        }
        else if (estaPausado)
        {
            audioSource.UnPause();
            estaPausado = false;
            Debug.Log("Jukebox Retomada");
        }
    }

    // Detecta quando o jogador entra na área da Jukebox
    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag(tagDoJogador))
        {
            jogadorPerto = true;
            Debug.Log("Pressione [E] para trocar de música ou [F] para pausar.");
        }
    }

    // Detecta quando o jogador sai da área da Jukebox
    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag(tagDoJogador))
        {
            jogadorPerto = false;
        }
    }
}