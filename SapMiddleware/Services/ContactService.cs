using AutoMapper;
using SapMiddleware.DTO;
using SapMiddleware.Repositories;

namespace SapMiddleware.Services
{
    public class ContactService
    {
        private readonly ContactRepository _contactRepository;
        private readonly IMapper _mapper;
    

        public ContactService(ContactRepository contactRepository, IMapper mapper)
        {
            _contactRepository = contactRepository;
            _mapper = mapper;
        }

        public async Task<ContactDto> GetContactAsync()
        {
            var sapContact = await _contactRepository.GetContactDtoAsync();
            return _mapper.Map<ContactDto>(sapContact);
        }
    }
}
