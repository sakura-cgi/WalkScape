using UnityEngine;
using UnityEngine.InputSystem;

public class Sc_PointSelector : MonoBehaviour
{
    [Header("Camera")]
    [SerializeField] private Camera targetCamera;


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
        if (Mouse.current.leftButton.wasPressedThisFrame)
        {
            SelectPoint();
        }
    }

    //=====Public=====


    //=====Private=====

    // マウスクリックでPointを選択する
    private void SelectPoint()
    {
        // マウス位置からRayを作成
        Ray ray = targetCamera.ScreenPointToRay(Mouse.current.position.ReadValue());
        Physics.Raycast(ray);

        // Debug Rayを可視化
        Debug.DrawRay(ray.origin, ray.direction * 10f, Color.red);
        Debug.Log($"Ray Origin: {ray.origin}, Direction: {ray.direction}");

    }
}
