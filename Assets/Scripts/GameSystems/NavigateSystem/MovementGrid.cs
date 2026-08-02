using System.Collections.Generic;
using UnityEngine;

public class MovementGrid : MonoBehaviour
{
    [SerializeField] private Vector2 _gridSize;
    public Vector2 gridSize => _gridSize;
    [SerializeField] private float _cellSize;
    public float cellSize => _cellSize;
    [SerializeField] private LayerMask _layerMask;
    private int _gridCountX;
    private int _gridCountY;
    public GridCell[,] grid { get; private set; }


    private void Start()
    {
        _gridCountX = Mathf.RoundToInt(_gridSize.x / _cellSize);
        _gridCountY = Mathf.RoundToInt(_gridSize.y / _cellSize);
        CreateGrid();

    }

    void CreateGrid()
    {
        grid = new GridCell[_gridCountX, _gridCountY];
        Vector3 worldBottomLeft = transform.position - Vector3.right * _gridSize.x * 0.5f - Vector3.forward * _gridSize.y * 0.5f;
        for (int x = 0; x < _gridCountX; x++)
        {
            for (int y = 0; y < _gridCountY; y++)
            {
                Vector3 worldPoint = worldBottomLeft + Vector3.right * x * _cellSize + Vector3.forward * y * _cellSize + new Vector3(_cellSize * 0.5f, 0, _cellSize * 0.5f);
                bool walkable = !Physics.CheckSphere(worldPoint, _cellSize * 0.5f, _layerMask);

                grid[x, y] = new GridCell(worldPoint, walkable, x, y);
            }
        }
    }

    public GridCell GetGridCell(Vector3 worldPosition)
    {
        float percentageX = (worldPosition.x + _gridSize.x * 0.5f) / _gridSize.x;
        float percentageY = (worldPosition.z + _gridSize.y * 0.5f) / _gridSize.y;

        int x = Mathf.Clamp(Mathf.FloorToInt(_gridCountX * percentageX), 0, _gridCountX - 1);
        int y = Mathf.Clamp(Mathf.FloorToInt(_gridCountY * percentageY), 0, _gridCountY - 1);

        return grid[x, y];
    }
    public List<GridCell> GetNeighborsOfCell(GridCell cell)
    {
        List<GridCell> neighbors = new List<GridCell>();
        for (int x = -1; x <= 1; x++)
        {
            for (int y = -1; y <= 1; y++)
            {
                if (x == 0 && y == 0)
                    continue;
                int checkX = cell.gridX + x;
                int checkY = cell.gridY + y;
                if (checkX >= 0 && checkX < _gridCountX && checkY >= 0 && checkY < _gridCountY)
                {
                    neighbors.Add(grid[checkX, checkY]);
                }
            }
        }
        return neighbors;
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = Color.white;
        Gizmos.DrawWireCube(transform.position, new Vector3(gridSize.x, 0.2f, gridSize.y));
    }
}
