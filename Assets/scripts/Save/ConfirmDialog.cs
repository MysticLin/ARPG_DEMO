using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ConfirmDialog : MonoBehaviour
{
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private TMP_Text messageText;
    [SerializeField] private Button confirmButton;
    [SerializeField] private Button cancelButton;
    private Action onConfirm;
    private Action onCancel;
    private void Awake()
    {
        transform.localScale = Vector3.one;
        confirmButton.onClick.AddListener(Confirm);
        cancelButton.onClick.AddListener(Cancel);
        Hide();

    }
    public void Show(string message,Action callback,Action cancelCallback=null)
    {
        onConfirm = callback;
        onCancel = cancelCallback;
        messageText.text = message;
        canvasGroup.alpha = 1f;
        canvasGroup.blocksRaycasts = true;
        canvasGroup.interactable = true;
    }
    private void Confirm()
    {
        Action callback = onConfirm;
        onConfirm = null;
        onCancel = null;
        Hide();
        callback?.Invoke();
    }
    private void Cancel()
    {
        Action callback=onCancel;
        onConfirm = null;
        onCancel = null;    
        Hide();
        callback?.Invoke();
    }

    private void Hide()
    {
        canvasGroup.alpha = 0f;
        canvasGroup.blocksRaycasts = false;
        canvasGroup.interactable = false;
    }
}
