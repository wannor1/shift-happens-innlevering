using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public class ComputerInteraction : MonoBehaviour
{
    [SerializeField] private ComputerDesktop desktop;
    [SerializeField] private Movement movement;
    [SerializeField] private FirstPersonCamera cameraController;
    [SerializeField] private TicketTrigger tickets;

    private readonly HashSet<Collider> workstations = new HashSet<Collider>();
    private bool previousCanMove;
    private bool previousCanLook;
    private bool previousCursorVisible;
    private CursorLockMode previousCursorLock;
    public bool IsOpen { get; private set; }

    private void Update()
    {
        // Escape går alltid ut av datamaskinen, også når et appvindu er åpent.
        if (IsOpen)
        {
            if (Input.GetKeyDown(KeyCode.Escape)) CloseComputer();
            return;
        }

        workstations.RemoveWhere(collider => collider == null || !collider.gameObject.activeInHierarchy);
        if (workstations.Count > 0 && Input.GetKeyDown(KeyCode.E)) OpenComputer();
    }

    public void OpenComputer()
    {
        if (IsOpen || desktop == null || movement == null || cameraController == null || tickets == null)
        {
            return;
        }

        // Tar vare på spillerkontrollene før musepekeren overlates til skrivebordet.
        previousCanMove = movement.canMove;
        previousCanLook = cameraController.canLook;
        previousCursorVisible = Cursor.visible;
        previousCursorLock = Cursor.lockState;
        IsOpen = true;
        movement.SetCanMove(false);
        cameraController.SetCanLook(false);
        tickets.SetComputerInUse(true);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        desktop.ShowDesktop();
    }

    public void CloseComputer()
    {
        if (!IsOpen) return;

        // Gjenoppretter kontrollene uten å endre spillklokken eller oppgavene.
        IsOpen = false;
        if (desktop != null) desktop.HideDesktop();
        if (movement != null) movement.SetCanMove(previousCanMove);
        if (cameraController != null) cameraController.SetCanLook(previousCanLook);
        if (tickets != null) tickets.SetComputerInUse(false);
        Cursor.lockState = previousCursorLock;
        Cursor.visible = previousCursorVisible;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Workstation")) workstations.Add(other);
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Workstation")) workstations.Remove(other);
    }

    private void OnDisable()
    {
        CloseComputer();
        workstations.Clear();
    }
}
