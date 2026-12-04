using System;
using UnityEngine;
using TMPro;
using Unbreathe.Physics;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Unbreathe.UI
{
    /// <summary>
    /// Controlador ligero de panel modal (Carta en hoja de papel o Pantalla de mensajes de celular).
    /// Pausa PlayerController3D al abrirse y cierra con Espacio, E, Esc o Clic izquierdo.
    /// Protegido contra Awake() en objetos inactivos y contra doble lectura en el mismo frame.
    /// </summary>
    public class SimpleDocumentModalUI : MonoBehaviour
    {
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text bodyText;
        [SerializeField] private PlayerController3D playerController;

        private bool isOpen = false;
        private int openedFrame = -1;
        private Action onClosedCallback;

        public bool IsOpen => isOpen;

        /// <summary>
        /// Actualiza el título y cuerpo antes de abrir el panel (permite reutilizar la hoja para la última página).
        /// </summary>
        public void SetContent(string title, string body)
        {
            if (titleText != null) titleText.text = title;
            if (bodyText != null) bodyText.text = body;
        }

        private void Awake()
        {
            if (panelRoot == null) panelRoot = gameObject;
            if (!isOpen && panelRoot != null)
            {
                panelRoot.SetActive(false);
            }
            if (playerController == null)
            {
                playerController = FindFirstObjectByType<PlayerController3D>();
            }
        }

        public void Open(Action onClosed = null)
        {
            if (isOpen) return;
            isOpen = true;
            openedFrame = Time.frameCount;
            onClosedCallback = onClosed;

            if (playerController == null) playerController = FindFirstObjectByType<PlayerController3D>();
            if (playerController != null) playerController.enabled = false;

            if (panelRoot != null)
            {
                Transform parent = panelRoot.transform.parent;
                if (parent != null && !parent.gameObject.activeSelf)
                {
                    parent.gameObject.SetActive(true);
                }
                panelRoot.SetActive(true);
            }
        }

        public void Close()
        {
            if (!isOpen) return;
            isOpen = false;

            if (panelRoot != null)
            {
                panelRoot.SetActive(false);
            }

            Action cb = onClosedCallback;
            onClosedCallback = null;
            if (cb != null)
            {
                cb.Invoke();
            }
            else if (playerController != null)
            {
                playerController.enabled = true;
            }
        }

        private void Update()
        {
            if (!isOpen) return;
            if (Time.frameCount <= openedFrame) return;

            if (CheckCloseInput())
            {
                Close();
            }
        }

        private bool CheckCloseInput()
        {
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null &&
                (Keyboard.current.spaceKey.wasPressedThisFrame ||
                 Keyboard.current.eKey.wasPressedThisFrame ||
                 Keyboard.current.escapeKey.wasPressedThisFrame))
            {
                return true;
            }
            if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            {
                return true;
            }
            return false;
#else
            return UnityEngine.Input.GetKeyDown(KeyCode.Space) ||
                   UnityEngine.Input.GetKeyDown(KeyCode.E) ||
                   UnityEngine.Input.GetKeyDown(KeyCode.Escape) ||
                   UnityEngine.Input.GetMouseButtonDown(0);
#endif
        }
    }
}
