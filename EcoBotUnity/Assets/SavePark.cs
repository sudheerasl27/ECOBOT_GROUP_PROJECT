using UnityEngine;
using System.Collections.Generic;
public partial class SavePark:MonoBehaviour {
 public List<Vector3> blocks=new List<Vector3>();
 public GameObject[] litter;
 public Transform bot;
 public Camera cam;
 public float seconds=180;
 public int target=20;
}
