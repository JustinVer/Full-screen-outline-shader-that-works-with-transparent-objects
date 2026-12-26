using System.Collections.Generic;
using JetBrains.Annotations;
using UnityEngine;

/// <summary>
/// Outline ID manager manages the outline color lookup texture and allows other obejcts to register and then change their outline color at runtime.s
/// </summary>
public class OutlineIDManager : MonoBehaviour
{
    
    #region Singleton instance
    private static OutlineIDManager instance;

    public static OutlineIDManager Instance
    {
        get
        {
            if (instance == null)
            {
                instance = FindFirstObjectByType<OutlineIDManager>();
                if (instance != null)
                {
                    instance.InitializeLookup();
                }
            }
            if (instance == null)
            {
                Debug.LogWarning("NO OutlineIDManager FOUND");
            }
            return instance;
        }
        private set
        {
            instance = value;
        }
    }
    #endregion

    [SerializeField, Tooltip("The max number of active objects that can be outlined at a time")] private int maxObjects = 4095;
    [SerializeField, Tooltip("The outlines width in pixels when the screen's height is equal to the reference height.")] private float outlineWidth = 2;
    [SerializeField, Tooltip("The reference height for the outline width. The outline's width scales based on the screen height.")] private float referenceScreenHeight = 1080f;

    public int LUTSize => maxObjects + 1;

    //The lookup texture is used by the outline render pass.
    public Texture2D ColorLookup => colorLookup;
    Texture2D colorLookup;

    //Objects and ID's
    readonly Dictionary<int, OutlineObject> objects = new();
    readonly Stack<int> availableIDs = new();
    Color[] lookupPixels;

    private void Awake()
    {
        Shader.SetGlobalFloat("_OutlineWidth", outlineWidth * Screen.height / referenceScreenHeight);
        if(Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        if (availableIDs.Count == 0 && lookupPixels == null && objects.Count == 0)
        {
            Instance = this;
            InitializeLookup();
        }
    }

    private void InitializeLookup()
    {
        colorLookup = new Texture2D(LUTSize, 1, TextureFormat.RGBAHalf, false, true)
        {
            name = "Outline Color Lookup",
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp
        };

        lookupPixels = new Color[LUTSize];

        for(int i = 1; i < maxObjects; i++)
        {
            availableIDs.Push(i);
        }

        UpdateLookupTexture();
    }

    /// <summary>
    /// Called to register an object to have an outline, make sure the OutlineObject is initialized and its colour has been set before registering the object.
    /// </summary>
    /// <param name="outlineObject">The OutlineObject script to be registered</param>
    /// <returns>The objects ID, this ID is used to look up the objects colour in the look up texture</returns>
    public int RegisterObject(OutlineObject outlineObject)
    {
        if(availableIDs.Count == 0)
        {
            Debug.LogError("Maximum outline object count reached! Objects may not be properly releasing there ID or you need to increase the max objects");
            return 0;
        }

        int id = availableIDs.Pop();
        objects.Add(id, outlineObject);
        UpdateColor(id, outlineObject.OutlineColor);

        return id;
    }

    /// <summary>
    /// Unregisters the id passed to the method.
    /// </summary>
    /// <param name="id">The id to unregister</param>
    public void UnregisterObject(int id)
    {
        if(id == 0 || !objects.Remove(id))
        {
            return;
        }
        lookupPixels[id] = Color.clear;
        availableIDs.Push(id);
        UpdateLookupTexture();
    }

    /// <summary>
    /// Can update the color in the lookup texture
    /// </summary>
    /// <param name="id">The id of the color to change</param>
    /// <param name="color">The new color</param>
    public void UpdateColor(int id, Color color)
    {
        if(id == 0 || !objects.ContainsKey(id))
        {
            return;
        }

        lookupPixels[id] = color;

        UpdateLookupTexture();
    }

    void UpdateLookupTexture()
    {
        colorLookup.SetPixels(lookupPixels);
        colorLookup.Apply(false, false);
    }

    private void OnDestroy()
    {
        if(Instance == this)
        {
            Instance = null;

            if(colorLookup != null)
            {
                Destroy(colorLookup);
            }
        }
    }

}
