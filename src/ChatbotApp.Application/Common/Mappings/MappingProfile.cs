using AutoMapper;
using ChatbotApp.Application.DTOs;
using ChatbotApp.Domain.Entities;

namespace ChatbotApp.Application.Common.Mappings;

public sealed class MappingProfile : Profile
{
    public MappingProfile()
    {
        CreateMap<Conversation, ConversationDto>()
            .ConstructUsing(c => new ConversationDto(
                c.Id,
                c.Title,
                c.CreatedAt,
                c.UpdatedAt,
                c.Messages != null ? c.Messages.Count : 0));

        CreateMap<Conversation, ConversationDetailDto>()
            .ConstructUsing((c, ctx) => new ConversationDetailDto(
                c.Id,
                c.Title,
                c.CreatedAt,
                c.UpdatedAt,
                ctx.Mapper.Map<List<MessageDto>>(c.Messages)));

        CreateMap<Message, MessageDto>()
            .ConstructUsing(m => new MessageDto(
                m.Id,
                m.ConversationId,
                m.Role,
                m.Content,
                m.Tokens,
                m.CreatedAt));
    }
}
