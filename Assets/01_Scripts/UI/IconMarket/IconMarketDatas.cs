using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class IconMarketDatas : MonoBehaviour
{
    public List<IconDatas> datas;

    public void IconBuyOrSelect(int id)
    {
        if (LocalDBManager.Instance.GetIconList().Contains(id))
        {
            LocalDBManager.Instance.SetIcon(id);
        }
        else
        {
            int amount = datas.Find(x => x.id == id).amount;
            int totalGold = LocalDBManager.Instance.GetGold();
            if (totalGold >= amount)
            {
                int newtotal = totalGold - amount;
                LocalDBManager.Instance.SetGold(newtotal);
                LocalDBManager.Instance.AddIcon(id);
                LocalDBManager.Instance.SetIcon(id);
            }
            else
            {
                Debug.Log("Not enough gold!");
            }
        }
    }
}

[System.Serializable]
public class IconDatas
{
    public int id;
    public int amount;
}