using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>
/// Generates a diffusion dither pattern texture for the Obra Dinn effect.
/// This creates a pattern similar to error-diffusion dithering (Floyd-Steinberg style).
/// </summary>
public class DiffusionPatternGenerator : MonoBehaviour
{
    [Header("Generation Settings")]
    public int textureSize = 64;
    public bool generateOnStart = false;
    
    [Header("Output")]
    public Texture2D generatedTexture;
    
    void Start()
    {
        if (generateOnStart)
        {
            generatedTexture = GenerateDiffusionPattern(textureSize);
        }
    }
    
    /// <summary>
    /// Generates a diffusion-style dither pattern.
    /// This simulates error-diffusion dithering by creating a gradient 
    /// and applying Floyd-Steinberg error distribution.
    /// </summary>
    public static Texture2D GenerateDiffusionPattern(int size)
    {
        Texture2D texture = new Texture2D(size, size, TextureFormat.R8, false);
        texture.filterMode = FilterMode.Point;
        texture.wrapMode = TextureWrapMode.Repeat;
        
        float[,] values = new float[size, size];
        
        // Create a gradient pattern
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                // Create a smooth gradient for the source
                float gradient = (float)(x + y) / (size * 2);
                values[x, y] = gradient;
            }
        }
        
        // Apply Floyd-Steinberg error diffusion
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float oldValue = values[x, y];
                float newValue = oldValue < 0.5f ? 0f : 1f;
                float error = oldValue - newValue;
                
                values[x, y] = newValue;
                
                // Distribute error to neighbors (wrapping)
                if (x + 1 < size)
                    values[x + 1, y] += error * 7f / 16f;
                else
                    values[0, y] += error * 7f / 16f;
                    
                if (y + 1 < size)
                {
                    if (x > 0)
                        values[x - 1, y + 1] += error * 3f / 16f;
                    else
                        values[size - 1, y + 1] += error * 3f / 16f;
                        
                    values[x, y + 1] += error * 5f / 16f;
                    
                    if (x + 1 < size)
                        values[x + 1, y + 1] += error * 1f / 16f;
                    else
                        values[0, y + 1] += error * 1f / 16f;
                }
            }
        }
        
        // Convert to texture
        Color[] pixels = new Color[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float v = Mathf.Clamp01(values[x, y]);
                pixels[y * size + x] = new Color(v, v, v, 1f);
            }
        }
        
        texture.SetPixels(pixels);
        texture.Apply();
        
        return texture;
    }
    
    /// <summary>
    /// Alternative: Generate a tileable diffusion pattern using a different approach
    /// that creates more organic-looking dither suitable for faces.
    /// </summary>
    public static Texture2D GenerateOrganicDiffusionPattern(int size)
    {
        Texture2D texture = new Texture2D(size, size, TextureFormat.R8, false);
        texture.filterMode = FilterMode.Point;
        texture.wrapMode = TextureWrapMode.Repeat;
        
        float[,] pattern = new float[size, size];
        
        // Initialize with multiple overlapping gradients for variety
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                // Combine multiple gradients at different angles
                float g1 = (float)(x + y) / (size * 2);
                float g2 = (float)(x + (size - y)) / (size * 2);
                float g3 = Mathf.Abs(Mathf.Sin(x * 0.3f) * Mathf.Cos(y * 0.3f));
                
                pattern[x, y] = (g1 + g2 + g3) / 3f;
            }
        }
        
        // Multiple passes of error diffusion for smoother result
        for (int pass = 0; pass < 3; pass++)
        {
            float[,] newPattern = new float[size, size];
            
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float oldValue = pattern[x, y];
                    float threshold = 0.5f + (Random.value - 0.5f) * 0.1f;
                    float newValue = oldValue < threshold ? 0f : 1f;
                    float error = oldValue - newValue;
                    
                    newPattern[x, y] = newValue;
                    
                    // Serpentine scanning for better results
                    bool leftToRight = (y % 2) == 0;
                    
                    int dx = leftToRight ? 1 : -1;
                    int nextX = (x + dx + size) % size;
                    int nextY = (y + 1) % size;
                    int prevX = (x - dx + size) % size;
                    
                    pattern[nextX, y] = Mathf.Clamp01(pattern[nextX, y] + error * 7f / 16f);
                    pattern[prevX, nextY] = Mathf.Clamp01(pattern[prevX, nextY] + error * 3f / 16f);
                    pattern[x, nextY] = Mathf.Clamp01(pattern[x, nextY] + error * 5f / 16f);
                    pattern[nextX, nextY] = Mathf.Clamp01(pattern[nextX, nextY] + error * 1f / 16f);
                }
            }
            
            pattern = newPattern;
        }
        
        // Convert to texture with slight variation
        Color[] pixels = new Color[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float v = pattern[x, y];
                pixels[y * size + x] = new Color(v, v, v, 1f);
            }
        }
        
        texture.SetPixels(pixels);
        texture.Apply();
        
        return texture;
    }

#if UNITY_EDITOR
    [ContextMenu("Generate and Save Diffusion Pattern")]
    public void GenerateAndSave()
    {
        generatedTexture = GenerateOrganicDiffusionPattern(textureSize);
        
        // Save as PNG
        byte[] bytes = generatedTexture.EncodeToPNG();
        string path = "Assets/ObraDinn/URP/DiffusionPattern.png";
        System.IO.File.WriteAllBytes(path, bytes);
        AssetDatabase.Refresh();
        
        Debug.Log($"Diffusion pattern saved to {path}");
    }
#endif
}
