using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace DialogBox
{
    public class TestDialogStarter:MonoBehaviour
    {
        [SerializeField] private InputActionReference _startDialog;
        [SerializeField] private InputActionReference _nextLine;

        [SerializeField] private Dialog dialog;

        private void OnEnable()
        {
            _startDialog.action.Enable();
            _nextLine.action.Enable();

            _startDialog.action.performed += StartDialog;
            _nextLine.action.performed += NextLine;
        }

        private void OnDisable()
        {
            _startDialog.action.Disable();
            _nextLine.action.Disable();

            _startDialog.action.performed -= StartDialog;
            _nextLine.action.performed -= NextLine;
        }

        private void StartDialog(InputAction.CallbackContext context)
        {
            DialogManager.Instance.SetCurrentDialog(dialog);
        }

        private void NextLine(InputAction.CallbackContext context)
        {
            DialogManager.Instance.ShowNextLine();
        }
    }
}