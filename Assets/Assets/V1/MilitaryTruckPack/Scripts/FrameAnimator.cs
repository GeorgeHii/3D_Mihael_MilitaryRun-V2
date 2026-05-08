using UnityEngine;
using System.Collections;

public class FrameAnimator : MonoBehaviour {

	public bool Loop = false;

	public string AttributeName;
	public int Columns;
	public int Rows;
	public float FPS;

	private int nextFrame = 0;
	private Material mat;
	private Vector2 texScale = new Vector2(1f,1f);
	private float frameCooldown;

	// Use this for initialization
	void Start ()
    {
        mat = GetComponent<Renderer>().material;
        GetComponent<Renderer>().material = mat;
        texScale.x /= Columns;
        texScale.y /= Rows;
        setScale();
        setFrame(nextFrame);
    }
	// Update is called once per frame
	void Update () {
		frameCooldown -= Time.deltaTime;
		if (frameCooldown <= 0f) {
			setFrame (nextFrame);
		}
	}

	private void setScale()
	{
		mat.SetTextureScale (AttributeName, texScale);
	}
    
    private void setFrame (int frame)
	{
		Vector2 offset = new Vector2 (0, 1);

		offset.x = (frame % Columns) * texScale.x;
		offset.y = (1f-texScale.y) - ((int)(frame / Columns) * texScale.y);
			
		mat.SetTextureOffset (AttributeName, offset);

		incrementFrame ();
		frameCooldown = 1.0f/FPS;
	}

	private void incrementFrame()
	{
		int totalFrames = Columns * Rows;
		if (nextFrame >= (totalFrames)) {
			if (Loop) {
				nextFrame %= totalFrames;
			} else {
				nextFrame = totalFrames;
				GetComponent<Renderer> ().enabled = false;
			}
		}
		nextFrame++;
	}

	public void Fire()
	{
		GetComponent<Renderer> ().enabled = true;
		nextFrame = 0;
		setFrame (nextFrame);
	}

}
