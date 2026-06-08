using System.Collections.Generic;
using UnityEngine;

public class PathFinder : MonoBehaviour
{
    [SerializeField] private Transform _startPosition;
    [SerializeField] private Transform _targetPosition;
    [SerializeField] private MovementGrid _MovementGrid;
    private int _straightCost = 10;
    private int _diagonalCost = 14;

    private void Update()
    {
        FindPath(_startPosition, _targetPosition);
    }

    public void FindPath(Transform fromPosition, Transform toPosition)
    {
        GridCell startCell = _MovementGrid.GetGridCell(fromPosition.position);
        GridCell endCell = _MovementGrid.GetGridCell(toPosition.position);

        List<GridCell> openList = new List<GridCell> { startCell };
        HashSet<GridCell> closedList = new HashSet<GridCell>();

        while (openList.Count > 0)
        {
            GridCell currentCell = openList[0]; //currentCell
            for (int i = 1; i < openList.Count; i++)
            {
                if (openList[i].fCost < currentCell.fCost || openList[i].fCost == currentCell.fCost && openList[i].hCost < currentCell.hCost)
                {
                    currentCell = openList[i];
                }
            }

            openList.Remove(currentCell);
            closedList.Add(currentCell);

            if (currentCell == endCell)
            {
                RetracePath(startCell, endCell, openList, closedList);
                return;
            }

            foreach (GridCell neighbor in _MovementGrid.GetNeighbors(currentCell))
            {
                if (closedList.Contains(neighbor) || !neighbor.isWalkable)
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
    private int GetDistance(GridCell a, GridCell b)
    {
        int distX = Mathf.Abs(a.gridX - b.gridX);
        int distY = Mathf.Abs(a.gridY - b.gridY);
        if (distX > distY)
        {
            return _diagonalCost * distY + _straightCost * (distX - distY);
        }
        return _diagonalCost * distX + _straightCost * (distY - distX);
    }

    private void RetracePath(GridCell startCell, GridCell endCell, List<GridCell> openList = null, HashSet<GridCell> closedList = null)
    {
        List<GridCell> path = new List<GridCell> { endCell };
        GridCell currentCell = endCell.parent;
        while (currentCell != startCell)
        {
            path.Add(currentCell);
            currentCell = currentCell.parent;
        }
        path.Reverse();
        _MovementGrid.path = path;
        _MovementGrid.closeList = closedList;
        _MovementGrid.openList = openList;
    }
}
