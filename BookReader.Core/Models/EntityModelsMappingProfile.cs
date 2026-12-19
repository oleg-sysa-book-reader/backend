using AutoMapper;
using BookReader.Core.Models.DTO.Books;
using BookReader.Core.Models.DTO.Learning;
using BookReader.Core.Models.DTO.Outbox;
using BookReader.Core.Models.DTO.Translation;
using BookReader.Core.Models.DTO.Users;
using BookReader.Core.Models.Entities;

namespace BookReader.Core.Models
{
    public class EntityModelsMappingProfile : Profile
    {
        public EntityModelsMappingProfile()
        {
            CreateMap<Book, BookDTO>().ReverseMap();
            CreateMap<Translation, TranslationDTO>().ReverseMap();
            CreateMap<Role, RoleDTO>().ReverseMap();

            CreateMap<UserDTO, User>()
               .ForMember(destination => destination.PasswordHash, options => options.Ignore())
               .ForMember(destination => destination.Role, options => options.Ignore())
               .ReverseMap();

            CreateMap<OutboxMessage, OutboxMessageDTO>().ReverseMap();

            CreateMap<LearningWord, LearningWordDTO>().ReverseMap()
                .ForMember(destination => destination.Translation, options => options.Ignore())
                .ForMember(destination => destination.User, options => options.Ignore());

            CreateMap<WordMeaning, WordMeaningDTO>()
    .ReverseMap()
    .ForMember(destination => destination.Translation,
        options => options.Ignore())
    .AfterMap((source, destination) =>
    {
        foreach (var synonym in destination.Synonyms)
            synonym.Meaning = destination;

        foreach (var example in destination.Examples)
            example.Meaning = destination;
    });

            CreateMap<WordExample, WordExampleDTO>()
                .ForMember(destination => destination.Source, options => options.MapFrom(source => source.Sentence))
                .ForMember(destination => destination.Translation, options => options.MapFrom(source => source.TranslationValue))
                .ReverseMap();

            CreateMap<WordSynonym, WordSynonymDTO>()
    .ReverseMap()
    .ForMember(destination => destination.Meaning,
        options => options.Ignore());

        }
    }
}
