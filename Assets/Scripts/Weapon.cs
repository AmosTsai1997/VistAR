using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Weapon : MonoBehaviour
{
    [Header("移動與旋轉設定")]
    [Tooltip("前進速度")]
    public float moveSpeed = 5f;
    [Tooltip("每秒旋轉角度 (X, Y, Z 軸)")]
    public Vector3 rotateSpeed = new Vector3(0f, 180f, 0f);
    [Tooltip("移動方向 (預設為世界座標正前方)")]
    public Vector3 moveDiraction = Vector3.forward;

    private bool isStopped = false;
    private Rigidbody rb;

    void Start()
    {
        rb = GetComponent<Rigidbody>();

    }
    private void FixedUpdate()
    {
        if ( GetKey(KeyDown(KeyCode.Space)) )
        {
            Move();
        }
    }
    void Move()
    {
        if (isStopped) return;
        // 處理移動
        Vector3 movement = moveDiraction.normalized * moveSpeed * Time.fixedDeltaTime;
        rb.MovePosition(movement);
        // 處理旋轉
        Quaternion deltaRotation = Quaternion.Euler(rotateSpeed * Time.fixedDeltaTime);
        rb.MoveRotation(rb.rotation * deltaRotation);
    }
    // 偵測碰撞
    void OnCollisionEnter(Collision collision) 
    {
        StopMovement();
    }

    // 若碰撞體勾選了 Is Trigger，則改由此觸發
    void OnTriggerEnter(Collider other)
    {
        StopMovement();
    }
    void StopMovement()
    {
        isStopped = true;
        // 清除殘餘速度
        rb.velocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
    }
}
