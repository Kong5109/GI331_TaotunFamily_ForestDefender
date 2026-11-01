using UnityEngine;

/// <summary>
/// Generic Singleton Base Class สำหรับ MonoBehaviour ใน Unity
/// รองรับการเข้าถึงส่วนกลางอย่างปลอดภัย และป้องกันปัญหา Duplicate Instance
/// </summary>
/// <typeparam name="T">คลาส Manager หรือ Service ที่ต้องการทำเป็น Singleton</typeparam>
public abstract class MonoSingleton<T> : MonoBehaviour where T : MonoBehaviour
{
    #region Variables & Properties
    public static T Instance
    {
        get
        {
            if (instance == null)
            {
                instance = FindFirstObjectByType<T>();
                if (instance == null)
                {
                    GameObject singletonObject = new GameObject(typeof(T).Name);
                    instance = singletonObject.AddComponent<T>();
                }
            }
            return instance;
        }
    }

    public static bool HasInstance => instance != null;

    private static T instance;

    [Header("Singleton Settings")]
    [SerializeField] private bool persistAcrossScenes = false;
    #endregion

    #region Unity Lifecycle Methods
    protected virtual void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this as T;

        if (persistAcrossScenes)
        {
            transform.SetParent(null);
            DontDestroyOnLoad(gameObject);
        }
    }

    protected virtual void OnDestroy()
    {
        if (instance == this)
        {
            instance = null;
        }
    }
    #endregion
}
