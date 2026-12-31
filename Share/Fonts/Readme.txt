BLOOM   /   Display type studies   0.1

Moonfold for scroll names and chapter cards
Inkstorm for combat milestones
Reed for short HUD labels

Copy the desired TTF into the Unity project's fonts folder under Assets. Create a TextMesh Pro SDF font asset for each face. Use a custom character set matching the font coverage below. Start with a 2048 atlas and inspect the fine serifs and brush tips at the actual display resolution. Assign the project's existing body font as fallback for missing characters.

Lowercase Latin input produces small capitals. All ten digits share the same advance within each font. These prototypes have basic spacing and no pair kerning. Use a separate text family for subtitles and localization. Test in Unity before shipping.

Characters in each font
 !"#%&'()*+,-./0123456789:;<=>?ABCDEFGHIJKLMNOPQRSTUVWXYZ[\]_abcdefghijklmnopqrstuvwxyz| –—‘’“”…
