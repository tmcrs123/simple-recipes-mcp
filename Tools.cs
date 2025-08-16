using System.ComponentModel;
using Amazon.DynamoDBv2;
using Amazon.DynamoDBv2.DataModel;
using Amazon.DynamoDBv2.DocumentModel;
using Amazon.DynamoDBv2.Model;
using ModelContextProtocol;
using ModelContextProtocol.Server;

[McpServerToolType]
public class DynamoDbTools
{
    public IDynamoDBContext DynamoDBContext { get; set; }
    public IAmazonDynamoDB DynamoDbClient { get; set; }

    public DynamoDbTools(IDynamoDBContext dynamoDBContext, IAmazonDynamoDB dynamoDbClient)
    {
        DynamoDBContext = dynamoDBContext;
        DynamoDbClient = dynamoDbClient;
    }

    [McpServerTool(Destructive = false, Idempotent = false, Name = "create_dynamo_db_table", OpenWorld = false, ReadOnly = false, Title = "Create recipes table")]
    [Description("Create the recipes table in dynamo db")]
    public async Task CreateRecipesTable(CancellationToken ct)
    {
        // Check if table already exists
        var existingTables = await DynamoDbClient.ListTablesAsync(ct);
        if (existingTables.TableNames.Contains("dinner-time-recipes"))
        {
            Console.WriteLine("Table 'dinner-time-recipes' already exists.");
            return;
        }

        CreateTableRequest createTableRequest = new CreateTableRequest()
        {
            BillingMode = BillingMode.PAY_PER_REQUEST,
            DeletionProtectionEnabled = false,
            AttributeDefinitions = new List<AttributeDefinition>()
            {
                new AttributeDefinition()
                {
                    AttributeName = "Id",
                    AttributeType = ScalarAttributeType.S // String type for Guid
                }
            },
            KeySchema = new List<KeySchemaElement>()
            {
                new KeySchemaElement(){AttributeName = "Id", KeyType = KeyType.HASH},
            },
            TableClass = TableClass.STANDARD,
            TableName = "dinner-time-recipes",
        };

        var response = await DynamoDbClient.CreateTableAsync(createTableRequest, ct);
        Console.WriteLine($"Table creation initiated. Status: {response.TableDescription.TableStatus}");

        // Wait for table to become active
        await WaitForTableToBecomeActive("dinner-time-recipes", ct);
    }

    [McpServerTool(Destructive = false, Idempotent = true, Name = "add_recipe", OpenWorld = false, ReadOnly = false, Title = "Add recipe")]
    [Description("Adds a recipe to the recipes table in dynamo db.")]
    public async Task AddRecipe(Recipe recipe)
    {
        // Check if recipe with the same Id already exists
        if (recipe.Id != Guid.Empty)
        {
            var existing = await DynamoDBContext.LoadAsync<Recipe>(recipe.Id);
            if (existing != null)
            {
                Console.WriteLine($"Recipe with Id {recipe.Id} already exists. Skipping add.");
                return;
            }
        }
        else
        {
            recipe.Id = Guid.NewGuid();
        }

        try
        {
            await DynamoDBContext.SaveAsync(recipe);

        }
        catch (System.Exception)
        {
            Console.WriteLine($"Recipe with Id {recipe.Id} added to 'dinner-time-recipes' table.");
            throw;
        }
    }

    [McpServerTool(Destructive = false, Idempotent = true, Name = "load_recipes", OpenWorld = false, ReadOnly = true, Title = "Load recipes")]
    [Description("Loads recipes for the database. Accepts the following filters as parameters: lastUsed, allowsBatching, alwaysOrder, name and tags")]
    public async Task<List<Recipe>> LoadRecipes(
        DateTime? lastUsed = null,
        bool? allowsBatching = null,
        bool? alwaysOrder = null,
        string? name = null,
        string[]? tags = null
    )
    {
        var conditions = new List<ScanCondition>();

        if (lastUsed.HasValue)
        {
            var cutoffDate = DateTime.UtcNow.AddMonths(-lastUsed.Value.Month);
            conditions.Add(new ScanCondition("LastUsed", ScanOperator.LessThan, cutoffDate));
        }
        if (allowsBatching.HasValue)
        {
            conditions.Add(new ScanCondition("AllowsBatching", ScanOperator.Equal, allowsBatching.Value));
        }
        if (alwaysOrder.HasValue)
        {
            conditions.Add(new ScanCondition("AlwaysOrder", ScanOperator.Equal, alwaysOrder.Value));
        }
        if (!string.IsNullOrEmpty(name))
        {
            conditions.Add(new ScanCondition("Name", ScanOperator.Equal, name));
        }
        if (tags != null && tags.Length > 0)
        {
            foreach (var tag in tags)
            {
                conditions.Add(new ScanCondition("Tags", ScanOperator.Contains, tag));
            }
        }

        var recipes = await DynamoDBContext.ScanAsync<Recipe>(conditions).GetRemainingAsync();
        return recipes;
    }

    [McpServerTool(Destructive = true, Idempotent = true, Name = "delete_recipe", OpenWorld = false, ReadOnly = true, Title = "Deletes a recipe")]
    [Description("Deletes a recipe.")]
    public async Task DeleteRecipe(Guid Id)
    {
        await DynamoDBContext.DeleteAsync<Recipe>(Id);
        Console.WriteLine($"Recipe with Id {Id} deleted from 'dinner-time-recipes' table.");
    }

    [McpServerTool(Destructive = true, Idempotent = false, Name = "update_recipe", OpenWorld = false, ReadOnly = true, Title = "Updates a recipe")]
    [Description("Updates a recipe.")]
    public async Task UpdateRecipe(Recipe recipe)
    {
        if (recipe.Id == Guid.Empty)
        {
            throw new ArgumentException("Recipe Id must not be empty for update.");
        }

        var existing = await DynamoDBContext.LoadAsync<Recipe>(recipe.Id);
        if (existing == null)
        {
            throw new KeyNotFoundException($"Recipe with Id {recipe.Id} does not exist.");
        }

        await DynamoDBContext.SaveAsync(recipe);
        Console.WriteLine($"Recipe with Id {recipe.Id} updated in 'dinner-time-recipes' table.");
    }

    [McpServerTool(Destructive = false, Idempotent = false, Name = "load_recipes", OpenWorld = false, ReadOnly = true, Title = "Load recipes by recipe id")]
    [Description("Load recipes from the database given a list of recipe ids.")]
    public async Task<List<Recipe>> LoadRecipesById(List<Guid> ids)
    {
            if (ids == null || ids.Count == 0)
            {
                throw new McpException("No Ids were provided");
            };

            var batchGet = DynamoDBContext.CreateBatchGet<Recipe>();
            foreach (var id in ids)
            {
                batchGet.AddKey(id);
            }
            await batchGet.ExecuteAsync();
            return batchGet.Results.ToList();
    }

    [McpServerTool(Destructive = false, Idempotent = true, Name = "count_recipes", OpenWorld = false, ReadOnly = true, Title = "Count recipes")]
    [Description("Returns the total number of recipes in the recipes table.")]
    public async Task<int> CountRecipes(List<ScanCondition>? conditions = null)
    {
        if (conditions == null)
        {
            conditions = new List<ScanCondition>();
        }
        var search = DynamoDBContext.ScanAsync<Recipe>(conditions);
        int count = 0;
        do
        {
            var batch = await search.GetNextSetAsync();
            count += batch.Count;
        } while (!search.IsDone);
        return count;
    }

    private async Task WaitForTableToBecomeActive(string tableName, CancellationToken ct)
    {
        var maxAttempts = 30;
        var attempt = 0;

        while (attempt < maxAttempts)
        {
            try
            {
                var response = await DynamoDbClient.DescribeTableAsync(tableName, ct);
                if (response.Table.TableStatus == TableStatus.ACTIVE)
                {
                    Console.WriteLine($"Table '{tableName}' is now active and ready to use.");
                    return;
                }

                Console.WriteLine($"Table status: {response.Table.TableStatus}. Waiting...");
                await Task.Delay(2000, ct); // Wait 2 seconds before checking again
                attempt++;
            }
            catch (ResourceNotFoundException)
            {
                Console.WriteLine($"Table '{tableName}' not found during status check. Waiting...");
                await Task.Delay(2000, ct);
                attempt++;
            }
        }

        throw new TimeoutException($"Table '{tableName}' did not become active within the expected time.");
    }

}