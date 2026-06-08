using UnityEngine;

public class GridCell
{
    public Vector3 position;
    public bool isWalkable;
    public GridCell parent;
    public int gCost, hCost;
    public int fCost => gCost + hCost;
    public int gridX, gridY;
    public GridCell(Vector3 position, bool isWalkable, int gridX, int gridY)
    {
        this.position = position;
        this.isWalkable = isWalkable;
        this.gridX = gridX;
        this.gridY = gridY;
    }
}
