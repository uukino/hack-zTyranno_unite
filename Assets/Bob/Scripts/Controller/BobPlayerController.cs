using UnityEngine;
using UnityEngine.InputSystem;

public class BobPlayerController : MonoBehaviour
{
    [SerializeField] private float moveSpeed = 5f;
    [SerializeField] private bool isSword;
    [SerializeField] private BobSword sword;
    [SerializeField] private bool isRocketLauncher;
    [SerializeField] private BobRocketLauncher rocketLauncher;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null)
        {
            if (keyboard.wKey.isPressed)
            {
                transform.position += Vector3.forward * moveSpeed * Time.deltaTime;
                transform.rotation = Quaternion.LookRotation(Vector3.forward);
            }
            if (keyboard.sKey.isPressed)
            {
                transform.position += Vector3.back * moveSpeed * Time.deltaTime;
                transform.rotation = Quaternion.LookRotation(Vector3.back);
            }
            if (keyboard.aKey.isPressed)
            {
                transform.position += Vector3.left * moveSpeed * Time.deltaTime;
                transform.rotation = Quaternion.LookRotation(Vector3.left);
            }
            if (keyboard.dKey.isPressed)
            {
                transform.position += Vector3.right * moveSpeed * Time.deltaTime;
                transform.rotation = Quaternion.LookRotation(Vector3.right);
            }
            if (keyboard.spaceKey.wasPressedThisFrame)
            {
                if (isSword) sword.Attack();
                if (isRocketLauncher) rocketLauncher.Fire(transform.eulerAngles);
            }
            if (Mouse.current.leftButton.wasPressedThisFrame) sword.Attack();
            if (Mouse.current.rightButton.wasPressedThisFrame) rocketLauncher.Fire(transform.eulerAngles);
        }
    }
}
