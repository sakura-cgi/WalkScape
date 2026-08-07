using UnityEngine;

public class Sc_Point : MonoBehaviour
{

    public int xIndex;
    public int zIndex;

    private float currentHeight;

    /*
    //=====Unity=====
     
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }
    */
    //=====Public=====

    //Pointのインデックスを初期化、各Pointの命名
    public void Initialize(int x, int z)
    {
        xIndex = x;
        zIndex = z;

        gameObject.name = $"Point({x},{z})";
    }

    //Pointの高さを設定
    public void SetHeight(float height)
    {
        currentHeight = height;

        transform.position = new Vector3(
            transform.position.x,
            currentHeight,
            transform.position.z
        );
    }

    //=====Private=====
}
