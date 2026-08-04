using System.Collections;
using DialogBox;
using TMPro;
using UnityEngine;

public class DialogManager : MonoBehaviour
{
    public static DialogManager Instance;

    [SerializeField] private TextMeshProUGUI text;
    [SerializeField] private GameObject dialogBox;
    [SerializeField] private PlayerStateMachine stateMachine;

    private Dialog _currentDialog;
    private Coroutine _typingCoroutine;
    private string _currentFullLine;
    private bool _isTyping;

    [SerializeField] private float letterDelay = 0.03f;

    private void Awake()
    {
        if (Instance == null)
            Instance = this;
        else
            Destroy(gameObject);

        dialogBox.SetActive(false);
    }

    public void SetCurrentDialog(Dialog dialog)
    {
        _currentDialog = dialog;
        dialogBox.SetActive(true);
        stateMachine.ChangeState(PlayerMovementState.InDialog);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        ShowNextLine();
    }

    public void ShowNextLine()
    {
        if (_isTyping)
        {
            StopCoroutine(_typingCoroutine);
            text.text = _currentFullLine;
            _isTyping = false;
            return;
        }

        string line = _currentDialog.GetNextLine();

        if (line == null)
        {
            CloseDialog();
            return;
        }

        _currentFullLine = line;
        _typingCoroutine = StartCoroutine(TypeLine(line));
    }

    private void CloseDialog()
    {
        dialogBox.SetActive(false);
        _currentDialog = null;
        
        // Restore previous movement state
        stateMachine.ChangeState(stateMachine.GetPreviousState());
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private IEnumerator TypeLine(string line)
    {
        _isTyping = true;
        text.text = "";

        foreach (char c in line)
        {
            text.text += c;
            yield return new WaitForSeconds(letterDelay);
        }

        _isTyping = false;
    }
}