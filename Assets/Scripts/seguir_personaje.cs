using UnityEngine;

public class CameraRigFollow : MonoBehaviour
{
    [Tooltip("Arrastra aquí el GameObject de tu personaje.")]
    [SerializeField] private Transform objetivo;

    [Tooltip("Suavizado opcional del seguimiento (0 = seguimiento instantáneo).")]
    [SerializeField] private float suavizado = 0f;

    private void LateUpdate()
    {
        if (objetivo == null) return;

        // Copiamos únicamente la posición del personaje, ignorando por completo su rotación
        if (suavizado <= 0f)
        {
            transform.position = objetivo.position;
        }
        else
        {
            transform.position = Vector3.Lerp(
                transform.position,
                objetivo.position,
                suavizado * Time.deltaTime
            );
        }
    }
}