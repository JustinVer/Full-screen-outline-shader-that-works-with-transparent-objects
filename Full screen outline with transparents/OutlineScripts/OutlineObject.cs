using UnityEngine;

/// <summary>
/// Helper script for an object that wants to be outlined.
/// </summary>
public class OutlineObject : MonoBehaviour
{
    static readonly int ObjectIDProperty = Shader.PropertyToID("_OutlineObjectID");

    [SerializeField, ColorUsage(true, true), Tooltip("The starting color of the outline for this object")] Color outineColor = Color.red;

    [SerializeField, Tooltip("The renderers for this game object, needed to set the material property blocks of the renderers")] Renderer[] objectRenderers;

    public Renderer[] ObjectRenderers
    {
        get => objectRenderers;

        set
        {
            if (objectRenderers != value)
            {
                objectRenderers = value;

                if (ObjectID != 0)
                {
                    UpdateProperties();
                }
            }
        }
    }

    MaterialPropertyBlock propertyBlock;
    
    //The colour lookup texture ID for this object, set by calling the RegisterObject method from the OutlineIDManager
    public int ObjectID { get; private set; }

    public Color OutlineColor
    {
        get => outineColor;

        set {
            if (outineColor != value)
            {
                outineColor = value;

                if (ObjectID != 0)
                {
                    OutlineIDManager.Instance.UpdateColor(ObjectID, OutlineColor);
                }
            }
        }
    }

    private void Awake()
    {
        propertyBlock = new MaterialPropertyBlock();
    }

    //Registers the object with the OutlineIDManager
    private void OnEnable()
    {
        ObjectID = OutlineIDManager.Instance.RegisterObject(this);

        UpdateProperties();
    }

    //Unregisters the object with the OutlineIDManager
    private void OnDisable()
    {
        if(OutlineIDManager.Instance != null)
        {
            OutlineIDManager.Instance.UnregisterObject(ObjectID);
        }

        ObjectID = 0;
    }

    /// <summary>
    /// Sets the properties on the renderers property block, currently just the objects ID.
    /// </summary>
    void UpdateProperties()
    {
        foreach (Renderer renderer in objectRenderers)
        {
            renderer.GetPropertyBlock(propertyBlock);
            propertyBlock.SetFloat(ObjectIDProperty, ObjectID);
            renderer.SetPropertyBlock(propertyBlock);
        }
    }
}
