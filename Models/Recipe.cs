using Amazon.DynamoDBv2.DataModel;

[DynamoDBTable("dinner-time-recipes")]
public class Recipe
{
    [DynamoDBHashKey]
    public Guid Id { get; set; }
    
    [DynamoDBProperty]
    public bool AllowsBatchCooking { get; set; }

    [DynamoDBProperty]
    public bool AlwaysOrder { get; set; }
    
    [DynamoDBProperty]
    public DateTime LastUsed { get; set; }
    
    [DynamoDBProperty]
    public required List<string> Ingredients { get; set; }
    
    [DynamoDBProperty]
    public List<string>? Tags { get; set; }
    
    [DynamoDBProperty]
    public required string CookingInstructions { get; set; }
    
    [DynamoDBProperty]
    public required string Name { get; set; }
}