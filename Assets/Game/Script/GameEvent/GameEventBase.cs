using UnityEngine;

public class GameEventBase : MonoBehaviour
{
    [SerializeField]
    private string _id;

    public string ID => _id;

    protected virtual void Start()
    {
        if (GameEventManager.Instance != null)
        {
            GameEventManager.Instance.Register(this);
        }
    }

    protected virtual void OnDestroy()
    {
        if (GameEventManager.Instance != null)
        {
            GameEventManager.Instance.Unregister(this);
        }
    }

    public virtual void Trigger()
    {
    }

    public virtual void Finish()
    {
    }
}
