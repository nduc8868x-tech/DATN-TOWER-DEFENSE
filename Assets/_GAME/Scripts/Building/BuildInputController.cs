using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

[DisallowMultipleComponent]
public class BuildInputController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Camera mainCamera;
    [SerializeField] private LayerMask buildPointLayer;
    [SerializeField] private GameSession gameSession;

    private bool warnedMissingLayer;
    private BarracksCombat rallySquad;
    public bool IsPlacingRally=>rallySquad!=null;
    public bool BeginRallyPlacement()
    {
        CancelRallyPlacement();
        if(gameSession==null||!gameSession.BuildAllowed||SelectedPoint==null||!SelectedPoint.IsOccupied)return false;
        var tower=SelectedPoint.CurrentTowerHandle.Instance;rallySquad=tower!=null?tower.GetComponent<BarracksCombat>():null;
        return rallySquad!=null;
    }
    public bool TryPlaceRally(Vector3 world)
    {
        if(gameSession==null||!gameSession.BuildAllowed||rallySquad==null){CancelRallyPlacement();return false;}
        if(!rallySquad.TrySetRally(world))return false;
        CancelRallyPlacement();SelectionChanged?.Invoke(SelectedPoint);return true;
    }
    public void CancelRallyPlacement(){rallySquad=null;}

    public BuildPoint SelectedPoint { get; private set; }

    public event Action<BuildPoint> SelectionChanged;
    public static Func<Vector2, bool> ExternalPointerBlocker;

    private void Awake()
    {
        if (mainCamera == null)
            mainCamera = Camera.main;

        if (gameSession == null)
            gameSession = GetComponent<GameSession>();
    }

    private void OnDisable()
    {
        ClearSelection();
    }

    private void Update()
    {
        if(IsPlacingRally&&((Mouse.current!=null&&Mouse.current.rightButton.wasPressedThisFrame)||(Keyboard.current!=null&&Keyboard.current.escapeKey.wasPressedThisFrame)))CancelRallyPlacement();
        if (gameSession != null && !gameSession.BuildAllowed)
        {
            ClearSelection();
            return;
        }

        if (!TryGetClickScreenPosition(out Vector2 screenPos, out int pointerId))
            return;

        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject(pointerId))
            return;

        // Query at the new pointer position too: InputSystemUIInputModule may update after this script.
        if (EventSystem.current != null)
        {
            var pointer = new PointerEventData(EventSystem.current) { position = screenPos };
            var hits = new System.Collections.Generic.List<RaycastResult>();
            EventSystem.current.RaycastAll(pointer, hits);
            if (hits.Count > 0) return;
        }

        if (ExternalPointerBlocker != null && ExternalPointerBlocker(screenPos))
            return;

        if (mainCamera == null)
            mainCamera = Camera.main;

        if (mainCamera == null)
            return;

        if (buildPointLayer.value == 0 && !warnedMissingLayer)
        {
            warnedMissingLayer = true;
            Debug.LogWarning("[BuildInputController] Build Point Layer chưa được chọn trong Inspector!", this);
        }

        float depth = Mathf.Abs(mainCamera.transform.position.z);
        Vector3 worldPos = mainCamera.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, depth));
        if(IsPlacingRally){TryPlaceRally(worldPos);return;}
        Collider2D hit = Physics2D.OverlapPoint(worldPos, buildPointLayer);

        if (hit != null && hit.TryGetComponent<BuildPoint>(out BuildPoint point))
            SelectPoint(point);
        else
        {
            BuildPoint visibleTower = null;
            float nearest = float.MaxValue;
            foreach (var candidate in FindObjectsByType<BuildPoint>(FindObjectsSortMode.None))
            {
                if (!candidate.IsOccupied || candidate.CurrentTowerHandle.Instance == null) continue;
                foreach (var renderer in candidate.CurrentTowerHandle.Instance.GetComponentsInChildren<SpriteRenderer>())
                {
                    var bounds = renderer.bounds;
                    if (!renderer.enabled || !renderer.gameObject.activeInHierarchy || worldPos.x < bounds.min.x ||
                        worldPos.x > bounds.max.x || worldPos.y < bounds.min.y || worldPos.y > bounds.max.y) continue;
                    float distance = ((Vector2)(worldPos - candidate.AnchorPosition)).sqrMagnitude;
                    if (distance < nearest) { nearest = distance; visibleTower = candidate; }
                }
            }
            if (visibleTower != null) SelectPoint(visibleTower);
            else ClearSelection();
        }
    }

    public void SelectPoint(BuildPoint point)
    {
        if (point == null)
        {
            ClearSelection();
            return;
        }

        if (SelectedPoint == point)
            return;

        CancelRallyPlacement();

        if (SelectedPoint != null)
            SelectedPoint.SetSelected(false);

        SelectedPoint = point;
        SelectedPoint.SetSelected(true);
        SelectionChanged?.Invoke(SelectedPoint);
    }

    public void ClearSelection()
    {
        CancelRallyPlacement();
        if (SelectedPoint == null)
            return;

        SelectedPoint.SetSelected(false);
        SelectedPoint = null;
        SelectionChanged?.Invoke(null);
    }

    private static bool TryGetClickScreenPosition(out Vector2 screenPos, out int pointerId)
    {
        if (Mouse.current != null)
        {
            if (Mouse.current.leftButton.wasPressedThisFrame)
            {
                screenPos = Mouse.current.position.ReadValue();
                pointerId = -1;
                return true;
            }

            screenPos = default;
            pointerId = -1;
            return false;
        }

        if (Touchscreen.current != null)
        {
            var primaryTouch = Touchscreen.current.primaryTouch;
            if (primaryTouch.press.wasPressedThisFrame)
            {
                screenPos = primaryTouch.position.ReadValue();
                pointerId = primaryTouch.touchId.ReadValue();
                return true;
            }
        }

        screenPos = default;
        pointerId = -1;
        return false;
    }
}
