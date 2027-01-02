namespace ucc.Models.Solver;

public sealed class Matrix
{
    public static readonly float DefaultCost = 100f;

    public int Rows { get; private set; } = 0;
    public int Cols { get; private set; } = 0;

    private Fraction[,] _matrix;

    private Dictionary<string, float> _costs = [];
    private List<string> _itemIndex = [];
    private List<Guid> _recipeIndex = [];

    #region Constructor
    public Matrix(List<Recipe> recipes, Dictionary<string, float> targets, Dictionary<string, float> costs, bool normaliseTime)
    {
        var seen = new HashSet<string>();
        var raws = new HashSet<string>();
        foreach (Recipe recipe in recipes)
        {
            _recipeIndex.Add(recipe.Guid);
            foreach ((string ingId, float ingAmount) in recipe.Ingredients)
            {
                if (seen.Add(ingId))
                {
                    _itemIndex.Add(ingId);
                    raws.Add(ingId);
                }
            }

            foreach ((string prodId, float prodAmount) in recipe.Products)
            {
                if (seen.Add(prodId))
                {
                    _itemIndex.Add(prodId);
                }
                raws.Remove(prodId);
            }
        }

        // Set cost dict for raw items
        foreach (string itemId in raws)
        {
            var cost = costs.GetValueOrDefault(itemId, DefaultCost);
            _costs[itemId] = cost;
            costs[itemId] = cost;
        }

        // Console.WriteLine("COSTS:");
        // InventoryService.SerialiseToJSON(costs);

        // Console.WriteLine("RAWS:");
        // Serialise(raws);

        var idToIndex = new Dictionary<string, int>();
        for (int index = 0; index < _itemIndex.Count; index++)
        {
            idToIndex[_itemIndex[index]] = index;
        }

        // Tableau:
        //              [items] [recipes] [cost]
        // [ recipes  ]
        // [item costs]
        // [target out]

        Cols = _itemIndex.Count + recipes.Count + 1;
        Rows = recipes.Count + _costs.Count + 1;
        _matrix = Fraction.Matrix(Rows, Cols, Fraction.Zero);

        int r = 0;
        foreach (Recipe recipe in recipes)
        {
            float time = normaliseTime ? (recipe.CraftingTime ?? 1) : 1;

            // add ingredient columns
            foreach (var ing in recipe.Ingredients)
            {
                var amount = ing.Amount / time;
                _matrix[r, idToIndex[ing.ItemId]] -= Fraction.FromDouble(amount);
            }

            // add products columns
            foreach (var prod in recipe.Products)
            {
                var amount = prod.Amount / time * recipe.ChanceNormalised;
                _matrix[r, idToIndex[prod.ItemId]] += Fraction.FromDouble(amount);
            }

            // set recipe-recipe value to 1
            _matrix[r, r + _itemIndex.Count] = Fraction.One;

            // set cost of recipe to 1
            _matrix[r, Cols - 1] = Fraction.One;
            r++;
        }

        // add raw resource rows and their cost
        foreach ((string itemId, float cost) in _costs)
        {
            if (!_itemIndex.Contains(itemId))
            {
                Cols -= 1;
                Rows -= 1;
                continue;
            }

            // set raw item input
            _matrix[r, idToIndex[itemId]] = Fraction.One;

            // set cost
            _matrix[r, Cols - 1] = Fraction.FromDouble(cost);
            r++;
        }

        // add Output row
        foreach ((string itemId, float amount) in targets)
        {
            _matrix[Rows - 1, idToIndex[itemId]] = Fraction.FromDouble(-amount);
        }
    }

    public Matrix(int cols = 0, int rows = 0)
    {
        _matrix = Fraction.Matrix(rows, cols, Fraction.Zero);
    }
    #endregion

    #region Get/Set
    public Dictionary<Guid, float> GetSolution()
    {
        Dictionary<Guid, float> recipeGuide = [];
        int skipItems = _itemIndex.Count;
        for (int i = 0; i < _recipeIndex.Count; i++)
        {
            // OutputOfCol(i) _itemIndex
            Fraction val = OutputOfCol(skipItems + i);
            if (val == Fraction.Zero)
                continue;

            recipeGuide[_recipeIndex[i]] = (float)val.ToFloat();
            // recipeGuide[_recipeIndex[i]] = (int)Math.Ceiling(val.ToFloat());
        }

        return recipeGuide;
    }

    public Dictionary<string, float> GetCosts()
    {
        return _costs;
    }

    public List<Guid> GetRecipes()
    {
        return _recipeIndex;
    }

    public List<string> GetItems()
    {
        return _itemIndex;
    }

    public Matrix Copy()
    {
        return new Matrix
        {
            Cols = this.Cols,
            Rows = this.Rows,
            _costs = this._costs.Select(x => x).ToDictionary(),
            _itemIndex = this._itemIndex.Select(x => x).ToList(),
            _recipeIndex = this._recipeIndex.Select(x => x).ToList(),
            _matrix = (Fraction[,])this._matrix.Clone(),
        };
    }

    public void MultiplyRow(int row, Fraction value)
    {
        for (int col = 0; col < Cols; col++)
        {
            _matrix[row, col] *= value;
        }
    }

    public Fraction ValueAt(int row, int col)
    {
        return _matrix[row, col];
    }

    public void SetValue(int row, int col, Fraction value)
    {
        _matrix[row, col] = value;
    }

    public Fraction CostOfRow(int row)
    {
        return _matrix[row, Cols - 1];
    }

    public Fraction OutputOfCol(int col)
    {
        return _matrix[Rows - 1, col];
    }

    /// <summary>
    /// Returns Costs that are either used in the matrix, or have non-default values
    /// </summary>
    /// <param name="costs"></param>
    /// <returns></returns>
    public Dictionary<string, float> FilterOutUnusedCosts(Dictionary<string, float> costs)
    {
        var newCosts = new Dictionary<string, float>();
        foreach ((string itemId, float cost) in costs)
        {
            if (_costs.ContainsKey(itemId) || cost != DefaultCost)
                newCosts[itemId] = cost;
        }
        return newCosts;
    }
    #endregion

    #region Print
    public void Print(bool isMixedFractions = false)
    {
        string items = string.Join(", ", _itemIndex);
        string recipes = string.Join(", ", _recipeIndex);
        string raws = string.Join(", ", _costs.Keys);

        Console.WriteLine($"Cols: {items}, {recipes}, cost");
        Console.WriteLine($"Rows: {recipes}, {raws}, output");

        for (int i = 0; i < Rows; i++)
        {
            string row = "";
            for (int j = 0; j < Cols; j++)
            {
                if (isMixedFractions)
                {
                    row += _matrix[i, j].ToStringMixed() + " ";
                }
                else
                {
                    row += _matrix[i, j].ToString() + " ";
                }

            }
            Console.WriteLine(row);
        }
    }
    #endregion
}