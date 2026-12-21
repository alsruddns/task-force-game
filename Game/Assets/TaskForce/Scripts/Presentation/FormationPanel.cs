using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TaskForce.Rts
{
    public sealed class FormationPanel : MonoBehaviour
    {
        private SquadFormation formation;
        private UnitCommand command;
        private GameObject overlay;
        private Font font;
        private Text status;
        private Text[] names;
        private Button[] leaders;
        private Button[] remove;
        private Button start;

        internal void Open(UnitCommand owner, FormationSettings settings, int availableSlots)
        {
            command = owner;
            if (settings.maxSquadSize > availableSlots)
                throw new ArgumentException("The map has fewer deployment slots than its formation capacity.");
            formation = new SquadFormation(settings);
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            overlay = new GameObject("Squad Formation", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            overlay.transform.SetParent(transform, false);
            var canvas = overlay.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = overlay.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(960, 640);
            scaler.matchWidthOrHeight = .5f;

            var shade = Element<Image>(overlay.transform, "Backdrop", new Vector2(0, 0), Vector2.zero);
            shade.rectTransform.anchorMin = Vector2.zero;
            shade.rectTransform.anchorMax = Vector2.one;
            shade.rectTransform.offsetMin = shade.rectTransform.offsetMax = Vector2.zero;
            shade.color = new Color(.025f, .045f, .055f, .95f);
            float height = 266 + settings.maxSquadSize * 38;
            var card = Element<Image>(overlay.transform, "Formation", new Vector2(580, height), Vector2.zero);
            card.rectTransform.anchorMin = card.rectTransform.anchorMax = new Vector2(.5f, .5f);
            card.rectTransform.pivot = new Vector2(.5f, .5f);
            card.color = new Color(.065f, .10f, .12f);

            var body = card.transform;
            Label(body, "Squad formation", 24, 24, 520, 38, 27);
            Label(body, $"Training map   |   Capacity {settings.maxSquadSize}", 24, 63, 520, 22, 15);
            var fieldBackground = Element<Image>(body, "Team Name", new Vector2(532, 36), new Vector2(24, -100));
            fieldBackground.color = new Color(.14f, .21f, .23f);
            var field = fieldBackground.gameObject.AddComponent<InputField>();
            field.targetGraphic = fieldBackground;
            field.characterLimit = settings.maxNameLength;
            field.textComponent = Label(field.transform, "", 10, 0, 510, 36, 17);
            field.placeholder = Label(field.transform, "Team name", 10, 0, 510, 36, 17);
            field.placeholder.color = new Color(.65f, .74f, .75f);
            field.onValueChanged.AddListener(value => { formation.TeamName = value; Refresh(); });

            float roleWidth = 524f / settings.roles.Length;
            for (int index = 0; index < settings.roles.Length; index++)
            {
                var role = settings.roles[index];
                ActionButton(body, $"Add {role.label} ({role.limit} max)", 24 + index * roleWidth, 150,
                    roleWidth - 8, () => Refresh(formation.Add(role.id)));
            }

            names = new Text[settings.maxSquadSize];
            leaders = new Button[names.Length];
            remove = new Button[names.Length];
            for (int index = 0; index < names.Length; index++)
            {
                int slot = index;
                int top = 192 + index * 38;
                names[index] = Label(body, "", 24, top, 300, 34, 16);
                leaders[index] = ActionButton(body, $"Leader {index + 1}", 330, top, 114,
                    () => { formation.SetLeader(formation.Members[slot]); Refresh(); });
                remove[index] = ActionButton(body, $"Remove {index + 1}", 452, top, 104,
                    () => { formation.Remove(formation.Members[slot]); Refresh(); });
            }

            status = Label(body, "", 24, height - 69, 530, 26, 16);
            status.color = new Color(.94f, .78f, .43f);
            ActionButton(body, "Use default squad", 24, height - 38, 190, () => Deploy(null));
            start = ActionButton(body, "Start combat", 374, height - 38, 182, () =>
            {
                if (formation.ValidationMessage() == null) Deploy(formation);
                else Refresh();
            });
            Refresh();
        }

        private void Refresh(string feedback = null)
        {
            var validation = formation.ValidationMessage();
            status.text = feedback ?? validation ?? "Ready to deploy.";
            start.interactable = validation == null;
            for (int index = 0; index < names.Length; index++)
            {
                bool occupied = index < formation.Members.Count;
                names[index].gameObject.SetActive(occupied);
                leaders[index].gameObject.SetActive(occupied);
                remove[index].gameObject.SetActive(occupied);
                if (!occupied) continue;
                var member = formation.Members[index];
                var rank = formation.DisplayRank(member);
                names[index].text = $"{index + 1}. {member.RoleLabel}   |   {rank}";
                leaders[index].interactable = formation.Leader != member;
                leaders[index].GetComponentInChildren<Text>().text = formation.Leader == member ? "Team leader" : "Make leader";
                remove[index].GetComponentInChildren<Text>().text = "Remove";
            }
        }

        private void Deploy(SquadFormation roster)
        {
            EventSystem.current?.SetSelectedGameObject(null);
            overlay.SetActive(false);
            command.Deploy(roster);
        }

        private Button ActionButton(Transform parent, string name, float x, float y, float width, Action action)
        {
            var background = Element<Image>(parent, name, new Vector2(width, 30), new Vector2(x, -y));
            background.color = new Color(.18f, .32f, .34f);
            var button = background.gameObject.AddComponent<Button>();
            button.targetGraphic = background;
            button.onClick.AddListener(() => action());
            Label(button.transform, name, 0, 0, width, 30, 15).alignment = TextAnchor.MiddleCenter;
            return button;
        }

        private Text Label(Transform parent, string value, float x, float y, float width, float height, int size)
        {
            var label = Element<Text>(parent, "Label", new Vector2(width, height), new Vector2(x, -y));
            label.font = font;
            label.fontSize = size;
            label.alignment = TextAnchor.MiddleLeft;
            label.color = new Color(.91f, .96f, .96f);
            label.raycastTarget = false;
            label.text = value;
            return label;
        }

        private static T Element<T>(Transform parent, string name, Vector2 size, Vector2 position)
            where T : Graphic
        {
            var child = new GameObject(name, typeof(RectTransform));
            child.transform.SetParent(parent, false);
            var rect = (RectTransform)child.transform;
            rect.pivot = rect.anchorMin = rect.anchorMax = new Vector2(0, 1);
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
            return child.AddComponent<T>();
        }
    }
}
