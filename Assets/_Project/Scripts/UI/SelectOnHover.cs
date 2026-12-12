using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(Selectable))]
public class SelectOnHover : MonoBehaviour, IPointerEnterHandler
{
    public void OnPointerEnter(PointerEventData eventData)
    {
        if (EventSystem.current == null) return;

        Selectable selectable = GetComponent<Selectable>();
        if (selectable != null && selectable.interactable)
            EventSystem.current.SetSelectedGameObject(gameObject);
    }
}