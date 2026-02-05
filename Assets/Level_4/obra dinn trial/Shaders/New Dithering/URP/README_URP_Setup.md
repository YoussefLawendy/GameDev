# Obra Dinn Effect - URP Setup Guide (Unity 6.3)

This guide explains how to set up the Obra Dinn dithering effect in the Universal Render Pipeline.

## Single-Pass Rendering (Based on Lucas Pope's Devlog)

This implementation uses the **single-pass technique** from Lucas Pope's Obra Dinn devlog. Instead of rendering the scene in two passes (sectioning + lighting), everything is packed into a single 32-bit RGBA output:

### How It Works

**Old Two-Pass Method (inefficient):**

1. **Pass 1 - Sectioning:** Renders vertex colors for edge detection
2. **Pass 2 - Lighting:** Runs full shader pipeline for lighting/textures
3. Combined in post-processing

**New Single-Pass Method (this implementation):**

- All data packed into one RGBA buffer per pixel
- Significantly faster (60fps vs 30fps in original Obra Dinn)
- Same visual quality

### RGBA Encoding

| Channel | Data                           | Purpose                                      |
| ------- | ------------------------------ | -------------------------------------------- |
| **R**   | Sectioning hash (lower 8 bits) | Edge detection between objects               |
| **G**   | Sectioning hash (upper 8 bits) | Edge detection (combined with R)             |
| **B**   | Lighting luminance (8 bits)    | Surface brightness for dithering             |
| **A**   | Surface type encoding          | Determines dither pattern & special handling |

### Alpha Channel Encoding

| Range    | Surface Type     | Dither Pattern              |
| -------- | ---------------- | --------------------------- |
| 0.0-0.1  | Walls/Floors     | Blue Noise                  |
| 0.1-0.2  | Characters/Faces | Diffusion                   |
| 0.2-0.4  | General Objects  | Bayer/Ordered               |
| 0.4-0.6  | Force Black      | Solid black                 |
| 0.6-0.8  | Force White      | Solid white                 |
| 0.8-0.95 | Dust Particles   | Blue Noise + dark inversion |
| 0.95-1.0 | Skybox           | Bayer (uses RGB luminance)  |

### Queue Tags for Draw Order

As Lucas Pope described, we use Unity's Queue tags:

- **Skybox:** `Queue = Background` - renders first
- **Objects:** `Queue = Geometry` - standard rendering
- **Dust:** `Queue = Transparent` - renders last, inverts in dark areas

---

## Files Created

- `ObraDinnSurface_URP.shader` - Main surface shader (single-pass output)
- `ObraDinnSkybox_URP.shader` - Skybox shader (Queue=Background)
- `ObraDinnDust_URP.shader` - Dust/particle shader (Queue=Transparent, inverts in darkness)
- `Dither_URP.shader` - Post-processing dither effect
- `Threshold_URP.shader` - Post-processing color threshold effect
- `ObraDinnRenderFeature.cs` - Render Feature for URP post-processing

---

## Step 1: Install/Configure URP

If you haven't already converted to URP:

1. **Window > Package Manager**
2. Search for **Universal RP** and install it
3. **Edit > Project Settings > Graphics**
4. Create a new **URP Asset**: Right-click in Project > **Create > Rendering > URP Asset (with Universal Renderer)**
5. Assign the URP Asset to the **Scriptable Render Pipeline Settings** slot

---

## Step 2: Create URP Materials

### Surface Material (for 3D objects)

1. Right-click in Project > **Create > Material**
2. Name it `ObraMat_URP`
3. Set shader to **Custom/ObraDinnSurface_URP**
4. Configure:
   - **Color**: Your object's base color
   - **Dither Mode**: Choose automatic or manual dithering pattern
     - `Auto`: Automatically selects based on surface orientation
     - `Bayer`: Ordered dithering (classic retro look)
     - `BlueNoise`: Noise-based dithering (walls/floors)
     - `Diffusion`: Error-diffusion style (faces/characters)
     - `ForceWhite`: Always render as white
     - `ForceBlack`: Always render as black
   - **Is Character**: Enable for character/face meshes (uses Diffusion in Auto mode)
   - **Main Tex**: Your texture (optional)
   - **Smoothness/Metallic**: Adjust as needed

### Dither Material (for post-processing)

1. Create a new Material named `Effects_Dither_URP`
2. Set shader to **Effects/Dither_URP**
3. Assign textures:
   - **Bayer Matrix**: `BayerMatrix.png` (from Assets/ObraDinn)
   - **Blue Noise**: `BlueNoise.png` (from Assets/ObraDinn)
   - **Diffusion Pattern**: Generate using the DiffusionPatternGenerator script, or use BlueNoise as fallback
4. Settings:
   - **Tiling**: `192.0` (default)
   - **Edge Threshold**: `0.1` (edge detection threshold)
   - **Skybox Dither**: Choose pattern for skybox (Bayer, BlueNoise, or Diffusion)

### Threshold Material (for post-processing)

1. Create a new Material named `Effects_Threshold_URP`
2. Set shader to **Effects/Threshold_URP**
3. Configure:
   - **BG (Background)**: Black `(0, 0, 0, 1)` or your dark color
   - **FG (Foreground)**: White `(1, 1, 1, 1)` or your light color

---

## Step 3: Add Render Feature to URP Renderer

1. Find your **Universal Renderer Data** asset (usually in a Settings or Rendering folder, or alongside your URP Asset)
2. Select it in the Project window
3. In the Inspector, scroll to **Renderer Features**
4. Click **Add Renderer Feature > Obra Dinn Render Feature**
5. Configure the settings:
   - **Render Pass Event**: `After Rendering Post Processing`
   - **Dither Material**: Assign `Effects_Dither_URP`
   - **Threshold Material**: Assign `Effects_Threshold_URP`
   - **Resolution Settings**:
     - Intermediate: `1640 x 940`
     - Final: `820 x 470`

---

## Step 4: Apply Materials to Objects

1. Select all 3D objects that should have the Obra Dinn look
2. Assign the `ObraMat_URP` material (or create variations)
3. **Important**: Objects need vertex colors for edge detection to work properly

### Material Setup by Object Type

| Object Type      | Shader              | Dither Mode           | Special Settings |
| ---------------- | ------------------- | --------------------- | ---------------- |
| Characters/Faces | ObraDinnSurface_URP | Auto or Diffusion     | ✓ Is Character   |
| Walls            | ObraDinnSurface_URP | Auto or BlueNoise     | -                |
| Floors/Ceilings  | ObraDinnSurface_URP | Auto or BlueNoise     | -                |
| Props/Objects    | ObraDinnSurface_URP | Auto or Bayer         | -                |
| Dust/Particles   | ObraDinnDust_URP    | -                     | Inverts in dark  |
| Skybox           | ObraDinnSkybox_URP  | -                     | Queue=Background |
| UI Elements      | ObraDinnSurface_URP | ForceWhite/ForceBlack | -                |

### Auto-Detection Logic

When **Dither Mode** is set to `Auto`:

- **Is Character** enabled → Diffusion dithering (organic, film-like grain)
- Normal pointing **up/down** (floors/ceilings) → Blue Noise
- Normal pointing **sideways** (walls) → Blue Noise
- **Angled surfaces** → Bayer (ordered dithering)

---

## Step 5: Generate Diffusion Pattern

1. Create an empty GameObject in your scene
2. Add the `DiffusionPatternGenerator` component
3. Right-click the component → **Generate and Save Diffusion Pattern**
4. Assign the generated `DiffusionPattern.png` to your Dither material's **Diffusion Pattern** slot

Alternatively, you can use the Blue Noise texture as a fallback for the diffusion slot.

---

## Step 6: Scene Setup

### Camera

- No additional scripts needed on the camera
- The Render Feature handles all post-processing automatically

### Lighting

- Use a single directional light for the classic Obra Dinn look
- Shadows will work automatically with URP

### Skybox

- Use the **Custom/ObraDinnSkybox_URP** shader for your skybox material
- Create a skybox material and set it in **Window > Rendering > Lighting > Environment**
- The shader uses `Queue = Background` to render first
- Automatically detected in post-processing (alpha = 1.0)
- Edge detection works between skybox and objects

### Dust/Particles

- Use the **Custom/ObraDinnDust_URP** shader for dust and particle effects
- Uses `Queue = Transparent` to render last
- **Automatic dark inversion**: Dust particles invert their color in dark areas for visibility
- Perfect for atmospheric effects like the original Obra Dinn

---

## Troubleshooting

### Effect not appearing

- Verify the Render Feature is added and enabled on the URP Renderer
- Check that materials are correctly assigned in the Render Feature
- Ensure you're using a Game camera (not Scene view)

### Pink/Magenta objects

- Materials need to be recreated with URP shaders
- Old Built-in RP materials won't work

### Dithering looks wrong

- Verify Dither and Noise textures are assigned
- Check texture import settings: **Wrap Mode = Repeat**, **Filter Mode = Point**

### Performance

- Adjust resolution settings in the Render Feature
- Lower intermediate/final resolution for better performance

---

## Migration Notes

### What Changed from Built-in RP

| Built-in RP                | URP                                               |
| -------------------------- | ------------------------------------------------- |
| `OnRenderImage()`          | Render Feature with Render Graph                  |
| `Graphics.Blit()`          | `Blitter.BlitTexture()`                           |
| Surface Shaders            | Custom HLSL vertex/fragment                       |
| `CGPROGRAM`                | `HLSLPROGRAM`                                     |
| `#include "UnityCG.cginc"` | `#include "...Universal/ShaderLibrary/Core.hlsl"` |
| `tex2D()`                  | `SAMPLE_TEXTURE2D()`                              |
| `UnityObjectToClipPos()`   | `TransformObjectToHClip()`                        |

### Removed Components

- **ObraDinn.cs** - No longer needed; the Render Feature replaces it

---

## Optional: Volume-Based Control

For more advanced control, you could extend this to use URP's Volume system. This would allow you to:

- Animate effect intensity
- Enable/disable per-area
- Blend between different settings

---

## File Structure

```
Assets/Level_4/obra dinn trial/Shaders/New Dithering/URP/
├── ObraDinnSurface_URP.shader    # Main surface shader (single-pass)
├── ObraDinnSkybox_URP.shader     # Skybox shader (Queue=Background)
├── ObraDinnDust_URP.shader       # Dust/particle shader (Queue=Transparent)
├── Dither_URP.shader             # Dithering post-process
├── Threshold_URP.shader          # Color threshold post-process
├── ObraDinnRenderFeature.cs      # URP Render Feature
├── DiffusionPatternGenerator.cs  # Tool to generate diffusion patterns
└── README_URP_Setup.md           # This file
```

---

## Obra Dinn Features Implemented

Based on Lucas Pope's devlog:

1. ✅ **Single-pass scene rendering** - 48 bits packed into 32 bits
2. ✅ **Sectioning hash for edge detection** - Auto-generated per object
3. ✅ **Alpha channel surface encoding** - Determines dither pattern
4. ✅ **Queue tags for draw order** - Background/Geometry/Transparent
5. ✅ **Darkness check** - Wireframe lines invert in dark areas
6. ✅ **Dust inversion** - Particles visible on both light and dark backgrounds
7. ✅ **Auto-detection by normal** - Floors/walls/objects get appropriate dithering
8. ✅ **Manual override** - Section colors and dither modes can be set manually
