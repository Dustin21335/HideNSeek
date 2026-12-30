using GameNetcodeStuff;
using HideNSeek.Networking;
using HideNSeek.Roles;
using HideNSeek.Roles.Core;
using HideNSeek.Utils;
using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace HideNSeek.Menus
{
    internal class RolesMenu : MonoBehaviour
    {
        private const float ButtonSpacing = 97f;
        private const float TitleOffset = 58f;
        private const float TitleHeight = 40f;
        private const float TitleFontSize = 13f;
        private const float CrewFontSize = 16f;
        private const float CrewMargin = 15f;
        private const float CrewHeaderHeight = 50f;

        internal static readonly Dictionary<int, string> CrewNames = [];

        private static RolesMenu _current;

        private QuickMenuManager _quickMenu;
        private Button _hiderButton;
        private Button _seekerButton;
        private Button _spectatorButton;
        private Button _backButton;
        private Button _rolesButton;
        private TextMeshProUGUI _titleText;
        private TextMeshProUGUI _crewText;

        internal static void Create(QuickMenuManager quickMenu)
        {
            GameObject menu = new("RolesMenu", typeof(RectTransform));
            menu.SetActive(false);
            RectTransform rect = menu.GetComponent<RectTransform>();
            rect.SetParent(quickMenu.menuContainer.transform, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.sizeDelta = Vector2.zero;
            _current = menu.AddComponent<RolesMenu>();
            _current._quickMenu = quickMenu;
            _current.CreateCrewBox();
            _current.CreateButtons();
        }

        internal static void OnLanguageChanged(object sender, EventArgs args)
        {
            if (_current == null) return;
            SetText(_current._backButton, "Back");
            SetText(_current._rolesButton, "Roles");
        }

        private void CreateCrewBox()
        {
            RectTransform crewBox = Instantiate(_quickMenu.playerListPanel.transform.Find("Image"), transform).GetComponent<RectTransform>();
            foreach (Transform child in crewBox)
            {
                if (child.name != "Header") Destroy(child.gameObject);
            }
            _crewText = Instantiate(crewBox.Find("Header").GetComponent<TextMeshProUGUI>(), crewBox);
            _crewText.rectTransform.anchoredPosition = new Vector2(CrewMargin, -CrewHeaderHeight);
            _crewText.rectTransform.sizeDelta = crewBox.sizeDelta - new Vector2(CrewMargin * 2f, CrewHeaderHeight + CrewMargin);
            _crewText.enableWordWrapping = false;
            _crewText.enableAutoSizing = true;
            _crewText.fontSizeMin = 6f;
            _crewText.fontSizeMax = CrewFontSize;
            _crewText.lineSpacing = 20f;
        }

        private void CreateButtons()
        {
            Transform mainButtons = _quickMenu.mainButtonsPanel.transform;
            Button template = mainButtons.Find("Quit").GetComponent<Button>();
            Transform buttons = Instantiate(mainButtons, transform);
            foreach (Button button in buttons.GetComponentsInChildren<Button>(true)) Destroy(button.gameObject);
            _hiderButton = AddButton(template, buttons, 3, "Hider", () => RoleNetworking.RequestRole(RoleType.Hider));
            _seekerButton = AddButton(template, buttons, 2, "Seeker", () => RoleNetworking.RequestRole(RoleType.Seeker));
            _spectatorButton = AddButton(template, buttons, 1, "Spectator", () => RoleNetworking.RequestRole(RoleType.Spectator));
            _backButton = AddButton(template, buttons, 0, "Back", _quickMenu.CloseQuickMenuPanels);
            RectTransform buttonRect = _hiderButton.GetComponent<RectTransform>();
            _titleText = Instantiate(_crewText, buttons);
            _titleText.rectTransform.anchorMin = buttonRect.anchorMin;
            _titleText.rectTransform.anchorMax = buttonRect.anchorMax;
            _titleText.rectTransform.pivot = new Vector2(0.5f, 0f);
            _titleText.rectTransform.localScale = buttonRect.localScale;
            _titleText.rectTransform.anchoredPosition = buttonRect.anchoredPosition + new Vector2(0f, TitleOffset);
            _titleText.rectTransform.sizeDelta = new Vector2(buttonRect.sizeDelta.x, TitleHeight);
            _titleText.fontSizeMax = TitleFontSize;
            _titleText.alignment = TextAlignmentOptions.BottomLeft;
            _titleText.enableWordWrapping = true;
            foreach (Button button in mainButtons.GetComponentsInChildren<Button>(true).Where(b => b != template)) button.GetComponent<RectTransform>().anchoredPosition += new Vector2(0f, ButtonSpacing);
            _rolesButton = AddButton(template, mainButtons, 1, "Roles", Open);
        }

        private static Button AddButton(Button template, Transform parent, int row, string key, UnityAction onClick)
        {
            Button button = Instantiate(template, parent);
            button.GetComponent<RectTransform>().anchoredPosition += new Vector2(0f, ButtonSpacing * row);
            button.gameObject.AddComponent<CanvasGroup>();
            SetText(button, key);
            button.onClick = new Button.ButtonClickedEvent();
            button.onClick.AddListener(onClick);
            button.onClick.AddListener(() => HUDManager.Instance.UIAudio.PlayOneShot(GameNetworkManager.Instance.buttonPressSFX));
            return button;
        }

        private static void SetText(Button button, string key)
        {
            button.GetComponentInChildren<TextMeshProUGUI>(true).text = $"> {TranslationUtils.Translate(key)}";
        }

        private void Open()
        {
            _quickMenu.EnableUIPanel(gameObject);
            _quickMenu.mainButtonsPanel.SetActive(false);
            _backButton.Select();
        }

        private void Update()
        {
            PlayerControllerB player = GameNetworkManager.Instance.localPlayerController;
            if (player == null) return;

            Role role = player.GetComponent<Role>();
            bool inShip = StartOfRound.Instance.inShipPhase;
            bool random = Plugin.ConfigEnableRandomRoles.Value;
            bool spectatorsEnabled = Plugin.ConfigEnableSpectators.Value;
            string title = random ? "RolesAreRandom" : "PickRole";

            _titleText.text = TranslationUtils.Translate(inShip ? title : "PickRoleInOrbit");

            UpdateButton(_hiderButton, "Hider", role is HiderRole, inShip && !random);
            UpdateButton(_seekerButton, "Seeker", role is SeekerRole, inShip && !random);

            _spectatorButton.gameObject.SetActive(spectatorsEnabled);
            if (spectatorsEnabled) UpdateButton(_spectatorButton, "Spectator", role is SpectatorRole, inShip);

            _crewText.text = string.Join("\n", StartOfRound.Instance.allPlayerScripts
                .Where(p => p != null && (p.isPlayerControlled || p.isPlayerDead))
                .Select(p => $"{(p.GetComponent<Role>()?.Tag ?? $"[{TranslationUtils.Translate("NoRole")}]")} {GetCrewName(p)}"));
        }

        private static void UpdateButton(Button button, string key, bool picked, bool inShip)
        {
            button.GetComponentInChildren<TextMeshProUGUI>().text = $"> {TranslationUtils.Translate(key)} {(picked ? "[X]" : "[ ]")}";

            CanvasGroup group = button.GetComponent<CanvasGroup>();
            group.alpha = inShip ? 1f : 0.2f;
            group.blocksRaycasts = inShip;
        }

        internal static string GetCrewName(PlayerControllerB player)
        {
            return CrewNames.GetValueOrDefault((int)player.playerClientId, player.playerUsername);
        }
    }
}