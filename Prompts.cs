using Microsoft.Extensions.AI;
using ModelContextProtocol.Server;

[McpServerPromptType]
public class Prompts
{
    [McpServerPrompt(Name = "create_weekly_meal_plan", Title = "Create weekly meal plan")]
    public ChatMessage CreateWeeklyMealPlan()
    {
        return new ChatMessage()
        {
            Role = ChatRole.User,
            Contents = new List<AIContent>()
            {
                new TextContent(@"
                I want you to create a meal plan for this week.
                I want 6 recipes that I haven't used in the past 3 weeks. Consider any recipes that dont have a lastUsed date as recipes that never been used so you can select them
                I want 1 fish recipe, 1 saladsm, 1 vegan or vegetarian recipe and 1 dessert. The remaing recipes must allow batching cooking.
                I want you to include any recipes that are set to always be ordered.
                I want you to output the list of recipes alongside their cooking instructions and ingredients needed for the recipe
                I want all ingredients for all recipes combined into a single supermarket list ordered alphabetically.
                Any duplicate ingredients should be removed.
                Any ingredients that are similiar must be combined into one as well. For example 'low-sodium black beans' and 'black beans' 
                After selecting all recipes, update the lastUsed date for the recipes you select to today's date.
                "),

            }
        };
    }

    [McpServerPrompt(Name = "add_recipe", Title = "Add a recipe")]
    public ChatMessage AddRecipe()
    {
        return new ChatMessage()
        {
            Role = ChatRole.User,
            Contents = new List<AIContent>()
            {
                new TextContent(@"
                Correct american english to british english. For example 'cilantro' is 'coriander' and 'aragula' is 'rocket'. Correct both the list of ingredients as well as the cooking instructions.
                Remove 'water' from the recipe if present.
                Remove adjectives like 'shredded','pure', 'fresh' or 'dried'. I just want the name of the ingredient.
                Before adding the recipe to the database, show me the recipe and ingredients so I can review it.
                "),

            }
        };
    }

}