using JetBrains.Annotations;
using UnityEngine;
using UnityEngine.SceneManagement;

public class MenuManager : MonoBehaviour
{
    public int cont = 0;
    public void IniciarJogo()
    {
        
        SceneManager.LoadScene("GamePlay_01");
    }

public void Pausar()
    {
        Debug.Log("Botão Pause Pressionado");
        Time.timeScale = 0;
        cont++;
        if (cont > 1)
        {
            cont = 0;
            Time.timeScale = 1;
        }
    

    }
public void MenuInicial()
    {
        
        SceneManager.LoadScene("MenuInicial");
    }




}