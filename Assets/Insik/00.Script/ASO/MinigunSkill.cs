using Hyunwoo.Scripts.Skill;
using UnityEngine;
using UnityEngine.InputSystem;

[CreateAssetMenu(menuName = "SkillSO/MinigunSkill", fileName = "MinigunSkill")]
public class MinigunSkill : SkillSO
{

    public GameObject miniGun;

    public override void Init()
    {
        miniGun = GameObject.Find("MiniGun");
    }

    public override void Run()
    {
        // if(Keyboard.current.pKey.wasPressedThisFrame) miniGun.SetActive(true);

    }


}
