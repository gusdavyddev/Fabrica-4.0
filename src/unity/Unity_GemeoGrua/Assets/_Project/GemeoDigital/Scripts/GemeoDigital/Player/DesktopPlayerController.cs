using UnityEngine;
using UnityEngine.InputSystem;

namespace GemeoDigital.Player
{
    [RequireComponent(typeof(CharacterController))]
    public class DesktopPlayerController : MonoBehaviour
    {
        [SerializeField] Camera cameraJogador;
        [SerializeField] float velocidadeAndar = 6f;
        [SerializeField] float velocidadeCorrer = 10f;
        [SerializeField] float sensibilidadeMouse = 0.12f;
        [SerializeField] float alturaOlhos = 1.72f;
        [SerializeField] float gravidade = -18f;
        [SerializeField] bool bloquearCursorAoIniciar = true;

        CharacterController _controller;
        float _pitch;
        float _velocidadeVertical;

        public void Configurar(Camera cameraRef)
        {
            cameraJogador = cameraRef;
            PrepararCamera();
        }

        void Awake()
        {
            _controller = GetComponent<CharacterController>();
            _controller.height = 1.8f;
            _controller.radius = 0.32f;
            _controller.center = new Vector3(0f, 0.9f, 0f);
            PrepararCamera();
        }

        void Start()
        {
            if (bloquearCursorAoIniciar)
                BloquearCursor();
        }

        void Update()
        {
            AtualizarCursor();
            OlharComMouse();
            Mover();
        }

        void PrepararCamera()
        {
            if (cameraJogador == null)
                cameraJogador = GetComponentInChildren<Camera>(true);

            if (cameraJogador == null)
                return;

            cameraJogador.transform.SetParent(transform, false);
            cameraJogador.transform.localPosition = new Vector3(0f, alturaOlhos, 0f);
            cameraJogador.transform.localRotation = Quaternion.identity;
            cameraJogador.tag = "MainCamera";
        }

        void AtualizarCursor()
        {
            var teclado = Keyboard.current;
            var mouse = Mouse.current;

            if (teclado != null && teclado.escapeKey.wasPressedThisFrame)
                LiberarCursor();

            if (mouse != null && mouse.leftButton.wasPressedThisFrame)
            {
                var hud = FindFirstObjectByType<UI.PlayerControlHud>();
                if (hud == null || !hud.Aberto)
                    BloquearCursor();
            }
        }

        void OlharComMouse()
        {
            var mouse = Mouse.current;
            if (Cursor.lockState != CursorLockMode.Locked || cameraJogador == null || mouse == null)
                return;

            Vector2 delta = mouse.delta.ReadValue() * sensibilidadeMouse;
            transform.Rotate(Vector3.up * delta.x);
            _pitch = Mathf.Clamp(_pitch - delta.y, -80f, 80f);
            cameraJogador.transform.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
        }

        void Mover()
        {
            var teclado = Keyboard.current;
            if (teclado == null)
                return;

            Vector2 entrada = Vector2.zero;
            if (teclado.wKey.isPressed) entrada.y += 1f;
            if (teclado.sKey.isPressed) entrada.y -= 1f;
            if (teclado.dKey.isPressed) entrada.x += 1f;
            if (teclado.aKey.isPressed) entrada.x -= 1f;

            entrada = Vector2.ClampMagnitude(entrada, 1f);

            bool correndo = teclado.leftShiftKey.isPressed || teclado.rightShiftKey.isPressed;
            float velocidade = correndo ? velocidadeCorrer : velocidadeAndar;
            Vector3 deslocamento = transform.TransformDirection(new Vector3(entrada.x, 0f, entrada.y)) * velocidade;

            if (_controller.isGrounded && _velocidadeVertical < 0f)
                _velocidadeVertical = -1f;

            _velocidadeVertical += gravidade * Time.deltaTime;
            deslocamento.y = _velocidadeVertical;

            _controller.Move(deslocamento * Time.deltaTime);
        }

        static void BloquearCursor()
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        static void LiberarCursor()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }
}
