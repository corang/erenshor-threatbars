using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ThreatBars
{
    internal class ThreatWindow : MonoBehaviour
    {
        private Rect boxRect;
        private bool isDragging = false;
        private Vector2 dragOffset;

        private bool isResizing = false;
        private Vector2 resizeOffset;
        private const float resizeHandleSize = 20f; // Increased for easier resizing

        // Class colors
        private static readonly Color defaultColor = new Color(0.2f, 0.6f, 1f, 0.6f);
        private static readonly Color PaladinColor = new Color(0.95f, 0.75f, 0.42f, 0.6f);
        private static readonly Color ArcanistColor = new Color(0.566f, 0.177f, 0.81f, 0.6f);
        private static readonly Color DuelistColor = new Color(0.82f, 0.02f, 0.01f, 0.6f);
        private static readonly Color DruidColor = new Color(0.26f, 0.44f, 0.19f, 0.6f);

        // Texture cache for colors
        private static readonly Dictionary<Color, Texture2D> colorTextures = new Dictionary<Color, Texture2D>();

        // Custom styles
        private GUIStyle customStyle;

        private void Awake()
        {
            // Load from config
            boxRect = new Rect(
                Mod.WindowX.Value,
                Mod.WindowY.Value,
                Mod.WindowWidth.Value,
                Mod.WindowHeight.Value
            );
        }

        private Texture2D GetTextureForColor(Color color)
        {
            if (!colorTextures.TryGetValue(color, out Texture2D tex))
            {
                tex = new Texture2D(1, 1);
                tex.SetPixel(0, 0, color);
                tex.Apply();
                colorTextures[color] = tex;
            }
            return tex;
        }

        private Color GetClassColor(string className)
        {
            switch (className)
            {
                case "Paladin": return PaladinColor;
                case "Arcanist": return ArcanistColor;
                case "Duelist": return DuelistColor;
                case "Druid": return DruidColor;
                default: return defaultColor;
            }
        }

        private void SaveRectToConfig()
        {
            Mod.WindowX.Value = boxRect.x;
            Mod.WindowY.Value = boxRect.y;
            Mod.WindowWidth.Value = boxRect.width;
            Mod.WindowHeight.Value = boxRect.height;
        }

        private Texture2D GetTriangleTexture(int size, Color color)
        {
            Texture2D tex = new Texture2D(size, size);
            Color clear = new Color(0, 0, 0, 0);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    // Fill pixels where x >= y (bottom right triangle)
                    if (x >= y)
                        tex.SetPixel(x, y, color);
                    else
                        tex.SetPixel(x, y, clear);
                }
            }
            tex.Apply();
            return tex;
        }

        private Texture2D GetLineTexture(Color color)
        {
            Texture2D tex = new Texture2D(1, 1);
            tex.SetPixel(0, 0, color);
            tex.Apply();
            return tex;
        }

        public void OnGUI()
        {

            // Create custom styles
            customStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 24,
                normal = { textColor = Color.white }
            };

            // Only render if not in excluded scenes
            string sceneName = SceneManager.GetActiveScene().name;
            if (sceneName == "Menu" || sceneName == "LoadScene" || sceneName == "Hidden" || sceneName == "Tutorial")
                return;

            // Draw the box with larger font
            GUI.Box(boxRect, "");

            // Draw the lock button in the top right corner
            Rect lockButtonRect = new Rect(boxRect.xMax - 108, boxRect.y + 4, 100, 36);
            string lockLabel = Mod.WindowLocked.Value ? "Locked" : "Unlocked";
            if (GUI.Button(lockButtonRect, lockLabel, customStyle))
            {
                Mod.WindowLocked.Value = !Mod.WindowLocked.Value;
                isDragging = false;
                isResizing = false;
            }

            string header = "Threat: No Target";

            // Draw resize handle (bottom-right corner) as a triangle
            Rect resizeRect = new Rect(boxRect.xMax - resizeHandleSize, boxRect.yMax - resizeHandleSize, resizeHandleSize, resizeHandleSize);
            Texture2D triangleTexture = GetTriangleTexture((int)resizeHandleSize, Color.white);
            GUI.DrawTexture(resizeRect, triangleTexture, ScaleMode.StretchToFill, alphaBlend: true, 0);

            // Try to get aggro info if available
            GameObject player = GameObject.Find("Player");
            List<AggroSlot> targetAggroList = null;
            if (player != null)
            {
                Character currentTarget = player.GetComponent<PlayerControl>().CurrentTarget;
                if (currentTarget != null && currentTarget.gameObject.GetComponent<NPC>() != null)
                {
                    targetAggroList = currentTarget.gameObject.GetComponent<NPC>().AggroTable;
                    header = $"Threat: {currentTarget.name}";
                }
            }

            GUI.Label(new Rect(boxRect.x + 8, boxRect.y + 4, boxRect.width - 16, 36), header, customStyle);

            // Draw a horizontal line below the header
            float lineY = boxRect.y + 40;
            Rect lineRect = new Rect(boxRect.x, lineY, boxRect.width, 2); // 2 pixels high
            GUI.DrawTexture(lineRect, GetLineTexture(Color.white));

            // Draw aggro list if available
            if (targetAggroList != null)
            {
                var sortedAggroList = targetAggroList.OrderByDescending(slot => slot.Hate).ToList();
                float lineHeight = 36f; // Height of each entry
                float entrySpacing = 4f; // Space between entries
                float startY = boxRect.y + 46f; // More space for title
                int totalHate = sortedAggroList.Sum(slot => slot.Hate);

                for (int i = 0; i < sortedAggroList.Count; i++)
                {
                    AggroSlot slot = sortedAggroList[i];
                    Stats charStats = slot.Player.gameObject.GetComponent<Stats>();
                    string charClass = charStats.CharacterClass.ClassName;
                    string charName = charStats.MyName;
                    Color barColor = GetClassColor(charClass);
                    Texture2D barTexture = GetTextureForColor(barColor);

                    string hateValue = slot.Hate.ToString();
                    int percent = totalHate > 0 ? (int)((slot.Hate * 100f) / totalHate) : 0;
                    string percentStr = $"({percent}%)";

                    // Progress bar background
                    float barWidth = (boxRect.width - 8) * percent / 100f;
                    float labelY = startY + i * (lineHeight + entrySpacing);
                    Rect barRect = new Rect(boxRect.x + 4, labelY, barWidth, lineHeight);
                    GUI.DrawTexture(barRect, barTexture);

                    // Calculate label positions
                    float labelX = boxRect.x + 8;
                    float labelWidth = boxRect.width - 16;

                    // Calculate widths for hateValue and percent
                    Vector2 percentSize = customStyle.CalcSize(new GUIContent(percentStr));
                    Vector2 hateValueSize = customStyle.CalcSize(new GUIContent(hateValue));

                    float percentX = labelX + labelWidth - percentSize.x;
                    float hateValueX = percentX - hateValueSize.x - 8; // 8px padding

                    // Draw character name (left aligned)
                    GUI.Label(new Rect(labelX, labelY, hateValueX - labelX - 8, lineHeight), charName, customStyle);

                    // Draw hate value (right next to percent, left aligned)
                    GUI.Label(new Rect(hateValueX, labelY, hateValueSize.x, lineHeight), hateValue, customStyle);

                    // Draw percent (right aligned)
                    GUI.Label(new Rect(percentX, labelY, percentSize.x, lineHeight), percentStr, customStyle);
                }
            }

            Event e = Event.current;

            if (!Mod.WindowLocked.Value)
            {
                // Handle dragging
                if (e.type == EventType.MouseDown && e.button == 0 && boxRect.Contains(e.mousePosition) && !lockButtonRect.Contains(e.mousePosition) && !resizeRect.Contains(e.mousePosition))
                {
                    isDragging = true;
                    GameData.DraggingUIElement = true;
                    dragOffset = e.mousePosition - new Vector2(boxRect.x, boxRect.y);
                    e.Use();
                }
                if (isDragging && e.type == EventType.MouseDrag)
                {
                    boxRect.position = e.mousePosition - dragOffset;
                    SaveRectToConfig();
                    Cursor.visible = true;
                    Cursor.lockState = CursorLockMode.None;
                    e.Use();
                }
                if (isDragging && e.type == EventType.MouseUp)
                {
                    isDragging = false;
                    GameData.DraggingUIElement = false;
                    // Optionally restore cursor state here if needed
                    e.Use();
                }

                // Handle resizing
                if (e.type == EventType.MouseDown && e.button == 0 && resizeRect.Contains(e.mousePosition))
                {
                    isResizing = true;
                    GameData.DraggingUIElement = true;
                    resizeOffset = new Vector2(boxRect.width, boxRect.height) - (e.mousePosition - new Vector2(boxRect.x, boxRect.y));
                    e.Use();
                }
                if (isResizing && e.type == EventType.MouseDrag)
                {
                    Vector2 newSize = e.mousePosition - new Vector2(boxRect.x, boxRect.y) + resizeOffset;
                    boxRect.width = Mathf.Max(200, newSize.x); // Increased min width
                    boxRect.height = Mathf.Max(80, newSize.y); // Increased min height
                    SaveRectToConfig();
                    e.Use();
                }
                if (isResizing && e.type == EventType.MouseUp)
                {
                    isResizing = false;
                    GameData.DraggingUIElement = false;
                    e.Use();
                }
            }
        }
    }
}
