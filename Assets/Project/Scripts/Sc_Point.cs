using UnityEngine;

public class Sc_Point : MonoBehaviour
{

    public int xIndex;
    public int zIndex;

    //キャリブレーション時の元の高さ
    private float baseHeight;
    //現在の高さオフセット
    private float waveOffset;
    //全体の高さオフセット
    private float totalOffset;



    //波の経過時間
    private float waveTime;
    //波が動いているか
    private bool isWaving;
    //波の設定
    [SerializeField] private float amplitude = 3.0f; //振幅
    [SerializeField] private float frequency = 0.5f; //周波数
    [SerializeField] private float decay = 0.5f; //減衰率
    private float waveStrength; //波の強さ


    /*
    //=====Unity=====
     
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    */

    // Update is called once per frame
    void Update()
    {
        if(isWaving)
        {
            UpdateWave();
        }
    }
    
    //=====Public=====

    //Pointのインデックスを初期化、各Pointの命名
    public void Initialize(int x, int z)
    {
        xIndex = x;
        zIndex = z;

        gameObject.name = $"Point({x},{z})";

        baseHeight = transform.localPosition.y;
    }

    //Pointが選択されたときの処理
    public void Selected(float strength)
    {
        Debug.Log(
            $"{name} selected! \n" +
            $"Strength : {strength}"
        );

        StartWave(strength);
    }

    // 波を開始
    public void StartWave(float strength)
    {
        waveTime = 0f;
        waveStrength = strength;
        isWaving = true;
    }

    //Offset
    public float GetWaveOffset()
    {
        return waveOffset;
    }

    public void ResetOffset()
    {
        totalOffset = 0f;
    }

    public void AddOffset(float offset)
    {
        totalOffset += offset;
    }

    public void ApplyOffset()
    {
        Vector3 position = transform.localPosition;
        position.y = baseHeight + totalOffset;
        transform.localPosition = position;
    }

    //=====Private=====

    private void UpdateWave()
    {
        waveTime += Time.deltaTime;

        // 振動　一秒間にfrequency回振動する
        float wave = Mathf.Sin(waveTime * frequency * Mathf.PI * 2f);

        // 時間経過による減衰
        float damping = Mathf.Exp(-decay * waveTime);

        // 最終的なオフセット
        waveOffset =
            wave
            * amplitude
            * waveStrength
            * damping;


        // 小さくなったら終了
        if (Mathf.Abs(waveOffset) < 0.001f)
        {
            waveOffset = 0f;

            isWaving = false;
        }
    }


}
