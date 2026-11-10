using UnityEngine;
using UnityEngine.InputSystem;

public class Sc_PointSelector : MonoBehaviour
{
    [Header("Camera")]
    [SerializeField] private Camera targetCamera;

    [Header("Strength")]
    [SerializeField, Range(0f, 1f)]
    private float inputStrength = 1.0f;

    [Header("Mode")]
    [SerializeField] private Sc_RippleManager rippleManager;

    [Space(30f)]

    [Header("Debug")]
    [SerializeField] private bool drawRay = false;

    //=====Unity=====
    /*
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }
    */

    // Update is called once per frame
    private void Update()
    {
        if (targetCamera == null || !targetCamera.isActiveAndEnabled
            || rippleManager == null || !rippleManager.CanStartRipple || Mouse.current == null)
            return;

        if (Mouse.current.leftButton.wasPressedThisFrame)
        {
            SelectPoint();
        }
    }

    //=====Public=====


    //=====Private=====

    //将来的にはMR入力に変換
    // マウスクリックでPointを選択する
    private void SelectPoint()
    {
        // マウス位置からRayを作成
        Ray ray = targetCamera.ScreenPointToRay(Mouse.current.position.ReadValue());

        if (Physics.Raycast(ray, out RaycastHit hit))
        {
            Sc_Point point = hit.collider.GetComponentInParent<Sc_Point>();

            if (point != null)
            {
                rippleManager.StartRipple(point, inputStrength);
            }
        }


        // Debug Rayを可視化
        if (drawRay)
        {
            Debug.DrawRay(ray.origin, ray.direction * 30f, Color.red, 2f);
            Debug.Log($"Ray Origin: {ray.origin}, Direction: {ray.direction}");
        }

    }
}
