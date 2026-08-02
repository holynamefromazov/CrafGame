
public class PricedGridCell
{
    public GridCell cell;
    public PricedGridCell parent;
    public int gCost, hCost;
    public int fCost => gCost + hCost;
    public PricedGridCell(GridCell cell) { this.cell = cell; }

}
