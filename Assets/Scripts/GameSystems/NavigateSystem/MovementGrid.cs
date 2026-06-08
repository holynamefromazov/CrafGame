using System.Collections.Generic;
using UnityEngine;

public class MovementGrid : MonoBehaviour
{
    [SerializeField] private Vector2 _gridSize;
    [SerializeField] private float _cellSize;
    [SerializeField] private LayerMask _layerMask;
    private int _gridCountX;
    private int _gridCountY;
    private GridCell[,] _grid;

    public List<GridCell> path;
    public List<GridCell> openList;
    public HashSet<GridCell> closeList;

    private void Start()
    {
        _gridCountX = Mathf.RoundToInt(_gridSize.x / _cellSize);
        _gridCountY = Mathf.RoundToInt(_gridSize.y / _cellSize);
        CreateGrid();

    }

    void CreateGrid()
    {
        _grid = new GridCell[_gridCountX, _gridCountY];
        Vector3 worldBottomLeft = transform.position - Vector3.right * _gridSize.x / 2 - Vector3.forward * _gridSize.y / 2;
        for (int x = 0; x < _gridCountX; x++)
        {
            for (int y = 0; y < _gridCountY; y++)
            {
                Vector3 worldPoint = worldBottomLeft + Vector3.right * x * _cellSize + Vector3.forward * y * _cellSize;
                bool walkable = !Physics.CheckSphere(worldPoint, _cellSize / 2, _layerMask);

                _grid[x, y] = new GridCell(worldPoint, walkable, x, y);
            }
        }
    }

    public GridCell GetGridCell(Vector3 worldPosition)
    {
        float percentageX = (worldPosition.x + _gridSize.x / 2) / _gridSize.x;
        float percentageY = (worldPosition.z + _gridSize.y / 2) / _gridSize.y;
        percentageX = Mathf.Clamp01(percentageX);
        percentageY = Mathf.Clamp01(percentageY);

        int x = Mathf.RoundToInt((_gridCountX - 1) * percentageX);
        int y = Mathf.RoundToInt((_gridCountY - 1) * percentageY);

        return _grid[x, y];
    }
    public List<GridCell> GetNeighbors(GridCell cell)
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
                    neighbors.Add(_grid[checkX, checkY]);
                }
            }
        }
        return neighbors;
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = Color.white;
        Gizmos.DrawWireCube(transform.position, new Vector3(_gridSize.x, 0.2f, _gridSize.y));

        if (_grid != null)
        {
            foreach (var cell in _grid)
            {
                if (path != null && path.Contains(cell))
                {
                    Gizmos.color = Color.cyan;
                }
                else if (openList != null && openList.Contains(cell))
                {
                    Gizmos.color = Color.green;
                }
                else if (closeList != null && closeList.Contains(cell))
                {
                    Gizmos.color = Color.yellow;
                }
                else if (!cell.isWalkable)
                {
                    Gizmos.color = Color.black;
                }
                else
                {
                    Gizmos.color = Color.white;
                }
                Gizmos.DrawCube(cell.position, Vector3.one * (_cellSize - 0.1f));
            }
        }
    }
}
