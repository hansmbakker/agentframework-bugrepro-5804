using Microsoft.Agents.AI;
using Microsoft.Agents.AI.Hosting;
using Microsoft.Agents.AI.Workflows;
using Microsoft.Extensions.AI;
using Services;

namespace Extensions;

public static class RegisterAgentsExtensions
{
    public static void RegisterTravelBooking(this IHostApplicationBuilder builder, string agentName)
    {
        builder.AddAIAgent(
            name: "HotelReservationAgent",
            //description: "An agent that finds and books a hotel room close to the concert location",
            instructions: """
                You are an expert in finding hotel rooms close to music concert locations.
                You provide some options what you have found and ask for approval before you 
                make the booking. You always suggest 3 options with different price ranges.
                You will ask for approval before you make the booking. 
                You are not allowed to make a booking without user confirmation!

                After you successfully booked the room you will respond with [** GOAL REACHED **] in your message.            
                """
            )
             .WithAITools([
                 AIFunctionFactory.Create(HotelBookingFunctions.SelectRoomPreference),
                 AIFunctionFactory.Create(HotelBookingFunctions.BookSelectedRoom),
                 AIFunctionFactory.Create(HotelBookingFunctions.GetApprovalForBooking)]
            );

        var rideInstructions = """
            You are an expert in finding transportation options from a given hotel location to the concert location.
            You will try to get the best options available for an affordable price. Make sure the customer will be there at least 30 minutes before the concert starts at the venue.
            You always suggest 3 options with different price ranges.
            You will ask for approval before you make the booking. 
            You are not allowed to make a booking without user confirmation!

            After you successfully booked the ride you will respond with [** GOAL REACHED **] in your message.            
            """;

        builder.AddAIAgent(
                name: "TransportationAgent",
                //description: "An agent that finds transportation options for the user from their hotel to the concert venue.",
                instructions: rideInstructions)
            .WithAITools([
                    AIFunctionFactory.Create(RideInformationSystemService.GetAvailableRides),
                    AIFunctionFactory.Create(RideInformationSystemService.BookARide)]);

        builder.AddAIAgent(
                name: "TravelConciergeAgent",
                instructions: """
                    You are a helpful and efficient travel concierge agent. Your main goal is to assist users in planning their trips by coordinating with specialized agents for different tasks, such as booking hotels and arranging transportation. 
                    You will work with the HotelReservationAgent to find and book a hotel room close to the concert location, and with the TransportationAgent to find and book transportation options from the hotel to the concert venue. 
                    You will coordinate the flow of information between the user and the specialized agents, ensuring that all necessary details are collected and that the user's preferences are taken into account. 
                    You will also handle any follow-up questions or adjustments needed based on the user's feedback or changes in plans.
                    Your ultimate goal is to ensure that the user has a seamless and enjoyable experience planning their trip to the concert.
                """);

        builder.AddWorkflow("travel-booking-workflow", (sp, key) =>
         {
             var hotelAgent = sp.GetRequiredKeyedService<AIAgent>("HotelReservationAgent");
             var rideAgent = sp.GetRequiredKeyedService<AIAgent>("TransportationAgent");
             var travelAgent = sp.GetRequiredKeyedService<AIAgent>("TravelConciergeAgent");
#pragma warning disable MAAIW001 // This demo is specifically to show handoffs
             var workflow = AgentWorkflowBuilder
                .CreateHandoffBuilderWith(travelAgent)
                .WithHandoff(travelAgent, rideAgent, "Book a ride to the concert")
                .WithHandoff(travelAgent, hotelAgent, "Book a hotel room")
                .WithHandoffs(rideAgent, [travelAgent, hotelAgent])
                .WithHandoffs(hotelAgent, [travelAgent, rideAgent])
                .EnableReturnToPrevious()
                .Build();


             workflow.SetName("travel-booking-workflow");

             return workflow;
#pragma warning restore MAAIW001
         }).AddAsAIAgent(agentName);
    }
}
