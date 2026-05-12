using System.Collections;
using Core.Interfaces;
using Core.States;
using DG.Tweening;
using Gameplay.Player;
using Gameplay.Shared;
using Systems.Camera;
using Systems.FloorSystem;
using UnityEngine;

namespace Gameplay.Interaction
{
    public class Portal : MonoBehaviour, IInteractable
    {
        [SerializeField] private Portal destination;
        [SerializeField] private Transform mSpawnPoint;
        [SerializeField] private Transform zoomOrigin;
        [SerializeField] private Transform zoomOutOrigin;
        [SerializeField] private Transform linkedDoor;

        [Header("Floor")]
        [SerializeField] private int nextFloor;

        [Header("Transition")]
        [SerializeField] private float fadeOutDuration = 0.4f;
        [SerializeField] private float zoomInDuration = 0.5f;
        [SerializeField] private float zoomInSize = 2.5f;
        [SerializeField] private float freezeDuration = 0.5f;
        [SerializeField] private float travelDuration = 0.8f;
        [SerializeField] private float deepZoomSize = 1.5f;
        [SerializeField] private float walkOutDuration = 0.6f;
        [SerializeField] private float fadeInDuration = 0.4f;
        [SerializeField] private float zoomOutDuration = 0.5f;
        
        [Header("Gizmos")]
        [SerializeField] private bool showGizmos = true;
        [SerializeField] private Color lineColor = Color.red;


        [Header("FX")]
        [SerializeField] private Material blurMat;

        private static bool _transitioning;
        private static readonly int BlurAmount = Shader.PropertyToID("_BlurAmount");

        public void Interact(PlayerInteractionController pic)
        {
            if (_transitioning) return;
            if (destination == null || destination.mSpawnPoint == null) return;

            GlobalTransitionRunner.Instance.StartCoroutine(
                TransitionSequence(pic.gameObject)
            );
        }

        private Vector3 GetUnscaledPosition(Transform t)
        {
            if (t == null) return Vector3.zero;
            var parallax = t.GetComponentInParent<FloorParallax>();
            if (parallax == null) return t.position;
            return parallax.GetPositionAtOriginalScale(t);
        }

        private void SnapDestinationParallax()
        {
            var parallax = destination.GetComponentInParent<FloorParallax>();
            if (parallax != null) parallax.SnapToTarget();
        }

        private IEnumerator TransitionSequence(GameObject player)
        {
            _transitioning = true;

            var rb = player.GetComponent<Rigidbody2D>();
            var sr = player.GetComponentInChildren<SpriteRenderer>();
            var col = player.GetComponent<Collider2D>();
            var state = player.GetComponent<PlayerStateController>();

            var camFollow = LazyFollowCamera2D.Instance;
            var cam = camFollow != null ? camFollow.GetCamera() : Camera.main;

            float defaultSize = camFollow != null ? camFollow.DefaultOrthoSize : cam.orthographicSize;

            int currentFloor = FloorManager.Instance != null ? FloorManager.Instance.CurrentFloor.FloorIndex : 0;
            bool goingDown = nextFloor < currentFloor;

            DOTween.Kill(cam.transform);
            DOTween.Kill(cam);
            if (sr) DOTween.Kill(sr);
            if (blurMat) blurMat.SetFloat(BlurAmount, 0);

            if (state) state.ChangeState(PlayerStates.Transitioning);

            if (rb)
            {
                rb.linearVelocity = Vector2.zero;
                rb.angularVelocity = 0;
            }

            if (col) col.enabled = false;
            if (sr) sr.DOFade(0, fadeOutDuration);

            yield return new WaitForSeconds(fadeOutDuration);

            if (camFollow) camFollow.SetFollowEnabled(false);

            if (goingDown)
                yield return DownSequence(player, rb, sr, cam, camFollow, defaultSize);
            else
                yield return UpSequence(player, rb, sr, cam, camFollow, defaultSize);

            if (col) col.enabled = true;
            if (state) state.ChangeState(PlayerStates.Idle);

            _transitioning = false;
        }


    private IEnumerator UpSequence(GameObject player, Rigidbody2D rb, SpriteRenderer sr, Camera cam, LazyFollowCamera2D camFollow, float defaultSize)
    {
        Vector3 zoomInPos = zoomOrigin ? zoomOrigin.position : transform.position;
        Vector3 zoomOutPos = zoomOutOrigin ? zoomOutOrigin.position : zoomInPos;

        yield return DOTween.Sequence()
            .Append(cam.transform.DOMove(
                new Vector3(zoomInPos.x, zoomInPos.y, cam.transform.position.z),
                zoomInDuration))
            .Join(DOTween.To(() => cam.orthographicSize, x => cam.orthographicSize = x, zoomInSize, zoomInDuration))
            .Join(blurMat ? DOTween.To(
                () => blurMat.GetFloat(BlurAmount),
                x => blurMat.SetFloat(BlurAmount, x),
                1f,
                zoomInDuration) : null)
            .WaitForCompletion();

        yield return new WaitForSeconds(freezeDuration);

        yield return DOTween.Sequence()
            .Append(cam.transform.DOMove(
                new Vector3(zoomOutPos.x, zoomOutPos.y, cam.transform.position.z),
                travelDuration))
            .Join(DOTween.To(() => cam.orthographicSize, x => cam.orthographicSize = x, deepZoomSize, travelDuration))
            .WaitForCompletion();

        Vector3 destPos = GetUnscaledPosition(destination.transform);
        if (rb) rb.position = destPos;
        else player.transform.position = destPos;

        FloorManager.Instance?.ChangeFloor(nextFloor);
        SnapDestinationParallax();

        Vector3 destZoom = destination.zoomOrigin
            ? destination.zoomOrigin.position
            : destination.transform.position;

        cam.transform.position = new Vector3(destZoom.x, destZoom.y, cam.transform.position.z);

        if (camFollow) camFollow.SetFollowEnabled(true);

        yield return DOTween.Sequence()
            .Join(sr ? sr.DOFade(1, fadeInDuration) : null)
            .Join(DOTween.To(() => cam.orthographicSize, x => cam.orthographicSize = x, defaultSize, zoomOutDuration))
            .Join(blurMat ? DOTween.To(
                () => blurMat.GetFloat(BlurAmount),
                x => blurMat.SetFloat(BlurAmount, x),
                0f,
                zoomOutDuration) : null)
            .WaitForCompletion();

        if (rb)
            rb.MovePosition(destination.mSpawnPoint.position);
        else
            player.transform.position = destination.mSpawnPoint.position;
    }
            
            
    private IEnumerator DownSequence(GameObject player, Rigidbody2D rb, SpriteRenderer sr, Camera cam, LazyFollowCamera2D camFollow, float defaultSize) 
    {
        Vector3 currentZoom = zoomOrigin ? zoomOrigin.position : transform.position;

        Vector3 destPortalPos = GetUnscaledPosition(destination.zoomOrigin);

        Vector3 destZoomOut = zoomOutOrigin.position;

        Vector3 destSpawn = GetUnscaledPosition(destination.mSpawnPoint);

        float camZ = cam.transform.position.z;

        yield return DOTween.Sequence()
            .Append(cam.transform.DOMove(new Vector3(currentZoom.x, currentZoom.y, camZ), zoomInDuration))
            .Join(DOTween.To(
                () => cam.orthographicSize,
                x => cam.orthographicSize = x,
                deepZoomSize,
                zoomInDuration))
            .Join(blurMat ? DOTween.To(
                () => blurMat.GetFloat(BlurAmount),
                x => blurMat.SetFloat(BlurAmount, x),
                1f,
                zoomInDuration) : null)
            .WaitForCompletion();

        yield return new WaitForSeconds(freezeDuration);

        if (rb)
        {
            rb.position = destSpawn;
            rb.linearVelocity = Vector2.zero;
        }
        else
        {
            player.transform.position = destSpawn;
        }

        FloorManager.Instance?.ChangeFloor(nextFloor);
        SnapDestinationParallax();
        yield return null;
        DOTween.Kill(cam.transform);
        DOTween.Kill(cam);

        Vector3 destZoomIn = destination.zoomOrigin ? destination.zoomOrigin.position : destination.transform.position;

        cam.transform.position = new Vector3(destination.linkedDoor.position.x, destination.linkedDoor.position.y, camZ);
        cam.orthographicSize = deepZoomSize;

        yield return DOTween.Sequence()
            .Append(cam.transform.DOMove(new Vector3(destZoomIn.x, destZoomIn.y, camZ), travelDuration))
            .Join(DOTween.To(
                () => cam.orthographicSize,
                x => cam.orthographicSize = x,
                zoomInSize,
                travelDuration))
            .WaitForCompletion();

        if (camFollow) camFollow.SetFollowEnabled(true);
        Sequence reveal = DOTween.Sequence();

        if (sr) reveal.Join(sr.DOFade(1f, fadeInDuration));

        reveal.Join(DOTween.To(
            () => cam.orthographicSize,
            x => cam.orthographicSize = x,
            defaultSize,
            zoomOutDuration));

        if (blurMat)
        {
            reveal.Join(DOTween.To(
                () => blurMat.GetFloat(BlurAmount),
                x => blurMat.SetFloat(BlurAmount, x),
                0f,
                zoomOutDuration));
        }

        if (rb)
        {
            reveal.Join(DOTween.To(
                () => (Vector3)rb.position,
                x => rb.MovePosition(x),
                destSpawn,
                walkOutDuration).SetEase(Ease.OutSine));
        }
        else
        {
            reveal.Join(player.transform.DOMove(destSpawn, walkOutDuration).SetEase(Ease.OutSine));
        }

        yield return reveal.WaitForCompletion(); 
    }
       
       
       
       
       
       

        private void OnDrawGizmos()
        {
            if (!showGizmos) return;
            if (destination == null || destination.mSpawnPoint == null) return;

            Gizmos.color = lineColor;

            Vector3 from = transform.position;
            Vector3 to = destination.mSpawnPoint.position;

            Gizmos.DrawLine(from, to);

            Gizmos.DrawSphere(to, 2f);

            DrawArrow(from, to);
        }

        private void OnDrawGizmosSelected()
        {
            if (destination == null || destination.mSpawnPoint == null) return;

            Gizmos.color = Color.yellow;

            Vector3 from = transform.position;
            Vector3 to = destination.mSpawnPoint.position;

            Gizmos.DrawLine(from, to);
            Gizmos.DrawSphere(to, 2f);
        }

        private void DrawArrow(Vector3 from, Vector3 to)
        {
            Vector3 direction = (to - from).normalized;

            float arrowHeadLength = 7f;
            float arrowHeadAngle = 50f;

            Vector3 right = Quaternion.Euler(0, 0, arrowHeadAngle) * -direction;
            Vector3 left = Quaternion.Euler(0, 0, -arrowHeadAngle) * -direction;

            Gizmos.DrawLine(to, to + right * arrowHeadLength);
            Gizmos.DrawLine(to, to + left * arrowHeadLength);
        }
    }
}
