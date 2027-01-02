# Art direction  /  every mark has a reason
![Cast](Cast.png)
Use the Girl's weight and the Goddess's lightness as the pose anchors. Red ribbons become teal brush curves. Keep the satchel on her left hip across views even where the sheet drifts. Fit a shared humanoid skeleton with separate secondary bones. Girl 1.68 m, brush 1.8 m. Goddess visually 1.85 m plus 0.18 m hover. Collision capsule unchanged. Preserve brush socket continuity through swaps. 
   
## Reference atlas
| File | Use |
|---|---|
| [Origin](Origin.png) | Early paper and value reference. Brush replaces sword. |
| [Girl red](GirlRed.png), [Goddess red](GoddessRed.png) | Weight vs remote brush, range and lily arc |
| [Girl black](GirlBlack.png), [Goddess black](GoddessBlack.png) | Armoured target, negative space and rising cut |
| [Girl blue](GirlBlue.png), [Goddess blue](GoddessBlue.png) | Boss framing, paired lake study |
| [Cast](Cast.png), [Subjects](Subjects.png) | Costume and creature reference. Confirm silhouettes at play distance. |
| [Play](Play.png) | Surfing late-stage colour density ceiling |
| [Worlds](Worlds.png) | Expansion composition and palette thumbnails |
| The three pictures in `Ink/` | How the ink between two places should look: a tide, fingers, a bloom (`Pour.hlsl`) |
| [Valley](Valley.png), [Gallery](Gallery.png) | Panoramic mood and results layout. Typeset every label at runtime. |

## Look development
Paper #F3E6CA, shadows #25202A, red #CE342C, green #388458, blue #255DBB, cyan #39BEBF, yellow #E8AD38, magenta #AC4281, pearl #FFFBEF, gilt #D3A149. Store as sRGB swatches. Mix lookup by pigment IDs, never average RGB numerically. Give ink separate dry edge and wet centre masks. World-space paper grain on terrain, subdued screen grain over scene only. Stylised URP lighting with two or three tonal bands, hand-authored normals, variable-width outline derived from vertex weights. Use instanced shared materials for crowds. Depth-faded fog builds three silhouettes at distance. Check temporal stability in motion before adding screen distortion.
 
R loaded crescent with bristle gaps, G branching angular splits, B tapering wave with foam, Y halo, C concentric lotus, M displaced duplicate, W fine crane contour and K empty cut. Use trail mesh along sampled brush tip, short head flash, secondary petals and fading ground trace. Reserve highest luminance for contact and telegraphs. Stage zero has one bright accent. Stage four may bend sky, reflect impossible mountains and repeat branches. Keep playable ground and collision stable. Disable strobes, repeated zooms and full-screen warp in reduced motion mode. Do not use gilding to convey damage alone.
 
## Procurement
For each asset log ID, source, publisher, proof of licence, seats, permitted commercial build and export uses, Unity and URP compatibility, rig, draw calls, disk size, dependencies, editability, adaptation hours, alternatives and verdict. Reject assets that require replacing core controls or compromise silhouette unless compelling measured savings. Evaluate in isolated import project. Confirm exported art rights separately from in-game display. Never redistribute third-party source files in this handoff. No purchased pack has been evaluated.
 
Commission briefs require editable sources plus FBX or layered image, explicit commercial rights, scale, pivots, LODs, named sockets, flat lighting turntable and in-game comparison. For painting kit request monochrome alpha masks plus colour regions, not flattened JPEGs. Review joints in surf crouch, silhouette at 100 px and one crowded screenshot before commissioning variants. All included PNGs are generated direction sheets, not production meshes or licensed third-party art.
