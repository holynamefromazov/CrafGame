using System.Collections.Generic;
using UnityEngine;

public class PathFinder : MonoBehaviour
{
    [SerializeField] private Transform _targetPosition;
    [SerializeField] private MovementGrid _MovementGrid;
    private List<PricedGridCell> path;
    private List<PricedGridCell> openList;
    private HashSet<PricedGridCell> closeList;
    private PricedGridCell[,] pricedGrid;
    private int _straightCost = 10;
    private int _diagonalCost = 14;

    [ContextMenu("Find Path")]
    public void FindPath() => FindPath(_targetPosition);
    public void FindPath(Transform targetPosition)
    {
        if (_MovementGrid == null || _MovementGrid.grid == null)
        {
            Debug.LogError("Movement grid is null.");
            return;
        }

        if (targetPosition == null)
        {
            Debug.LogError("Target position is null.");
            return;
        }

        path = null;
        pricedGrid = null;

        pricedGrid = new PricedGridCell[_MovementGrid.grid.GetLength(0), _MovementGrid.grid.GetLength(1)];
        for (int x = 0; x < _MovementGrid.grid.GetLength(0); x++)
        {
            for (int y = 0; y < _MovementGrid.grid.GetLength(1); y++)
            {
                pricedGrid[x, y] = new PricedGridCell(_MovementGrid.grid[x, y]);
            }
        }

        PricedGridCell startCell = GetPricedGridCell(transform);
        PricedGridCell endCell = GetPricedGridCell(targetPosition);

        openList = new List<PricedGridCell> { startCell };
        closeList = new HashSet<PricedGridCell>();

        while (openList.Count > 0)
        {
            PricedGridCell currentCell = openList[0];
            for (int i = 1; i < openList.Count; i++)
            {
                if (openList[i].fCost < currentCell.fCost || openList[i].fCost == currentCell.fCost && openList[i].hCost < currentCell.hCost)
                {
                    currentCell = openList[i];
                }
            }

            openList.Remove(currentCell);
            closeList.Add(currentCell);

            if (currentCell == endCell)
            {
                RetracePath(startCell, endCell);
                return;
            }

            foreach (var neighbor in GetNeighborsOfPricedCell(currentCell.cell))
            {
                if (closeList.Contains(neighbor) || !neighbor.cell.isWalkable)
                {
                    continue;
                }

                int moveCost = currentCell.gCost + GetDistance(currentCell, neighbor);
                if (moveCost < neighbor.gCost || !openList.Contains(neighbor))
                {
                    neighbor.gCost = moveCost;
                    neighbor.hCost = GetDistance(neighbor, endCell);
                    neighbor.parent = currentCell;

                    if (!openList.Contains(neighbor))
                    {
                        openList.Add(neighbor);
                    }
                }
            }
        }

    }

    private PricedGridCell GetPricedGridCell(Transform objectPosition)
    {
        GridCell gridCell = _MovementGrid.GetGridCell(objectPosition.position);
        return pricedGrid[gridCell.gridX, gridCell.gridY];
    }

    private int GetDistance(PricedGridCell a, PricedGridCell b)
    {
        int distX = Mathf.Abs(a.cell.gridX - b.cell.gridX);
        int distY = Mathf.Abs(a.cell.gridY - b.cell.gridY);
        if (distX > distY)
        {
            return _diagonalCost * distY + _straightCost * (distX - distY);
        }
        return _diagonalCost * distX + _straightCost * (distY - distX);
    }

    private void RetracePath(PricedGridCell startCell, PricedGridCell endCell)
    {
        path = new List<PricedGridCell> { endCell };
        PricedGridCell currentCell = endCell.parent;
        while (currentCell != null && currentCell != startCell)
        {
            path.Add(currentCell);
            currentCell = currentCell.parent;
        }
        if (endCell != startCell)
        {
            path.Add(startCell);
        }
        path.Reverse();
    }

    public List<PricedGridCell> GetNeighborsOfPricedCell(GridCell cell)
    {
        List<PricedGridCell> neighbors = new List<PricedGridCell>();
        for (int x = -1; x <= 1; x++)
        {
            for (int y = -1; y <= 1; y++)
            {
                if (x == 0 && y == 0)
                    continue;
                int checkX = cell.gridX + x;
                int checkY = cell.gridY + y;
                if (checkX >= 0 && checkX < pricedGrid.GetLength(0) && checkY >= 0 && checkY < pricedGrid.GetLength(1))
                {
                    neighbors.Add(pricedGrid[checkX, checkY]);
                }
            }
        }
        return neighbors;
    }

    private void OnDrawGizmosSelected()
    {
        if (path != null)
        {
            foreach (var pricedCell in pricedGrid)
            {
                if (path != null && path.Contains(pricedCell)) // Path
                {
                    Gizmos.color = new Color(0.5f, 1f, 1f, 0.5f); ;
                }
                else if (!pricedCell.cell.isWalkable) // Not walkable
                {
                    Gizmos.color = new Color(0f, 0f, 0f, 0.5f); ;
                }
                else // Walkable
                {
                    Gizmos.color = new Color(1f, 1f, 1f, 0.1f);
                }
                Gizmos.DrawCube(pricedCell.cell.position, new Vector3(_MovementGrid.cellSize, 0.1f, _MovementGrid.cellSize));
            }
        }
    }
}
