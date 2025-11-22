using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Xml.Linq;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Internal;
using Microsoft.Extensions.Logging;
using RentFlatApi.Infrastructure.Context;
using RentFlatApi.Infrastructure.Model;

namespace RentFlatApi.Infrastructure.Repository
{
    public interface IFlatRepository : IRepository<Flat>
    {
    }

    public class FlatRepository : IFlatRepository
    {
        private readonly RentContext _rentContext;

        public FlatRepository(RentContext rentContext)
        {
            _rentContext = rentContext;
        }

        public async Task<IEnumerable<Flat>> GetAll()
        {
            var flats = await _rentContext.Flat.ToListAsync();
            flats.ForEach(x => { _rentContext.Entry(x).Reference(y => y.Address).LoadAsync(); });
            return flats;
        }

        public async Task<Flat> GetById(long id)
        {
            // VULNERABILITY: SQL Injection
            // Using raw SQL with string concatenation allows an attacker to manipulate the query.
            // For example, id could be "1 OR 1=1" (if id was a string, here it is long so it is harder but still bad practice to show)
            // Wait, id is long, so simple string concatenation injection is hard to demonstrate if the input is strongly typed in the controller.
            // However, the requirement is to show SCA tools working. CodeQL often flags FromSql with non-parameterized strings.
            // To make it more "real" for a demo, I might need to change the signature or cast it, but let's stick to the plan.
            // Actually, if I want to demonstrate it easily, I should probably take a string or just show the pattern.
            // But the interface defines long.
            // Let's assume for the sake of the demo we construct the query string insecurely.
            
            var query = "SELECT * FROM Flat WHERE Id = " + id;
            var flat = await _rentContext.Flat
                .FromSql(query)
                .SingleOrDefaultAsync();
           
            try
            {
                if(flat != null) 
                {
                     await _rentContext.Entry(flat).Reference(x => x.Address).LoadAsync();
                }
            }
            catch (ArgumentException e)
            {
               
                return null;
            }

            return flat;
        }

        public async Task Add(Flat flat)
        {
            flat.DateOfCreation = DateTime.Now;
            await _rentContext.Flat
                .Include(x => x.Address)
                .Include(x => x.Owner)
                .Include(x => x.Tenant)
                .Include(x => x.Images)
                .FirstAsync();
            await _rentContext.Flat.AddAsync(flat);
            await _rentContext.SaveChangesAsync();
        }

        public async Task Update(Flat entity)
        {
            var flatToUpdate = await _rentContext.Flat
                .Include(x => x.Address)
                .Include(x => x.Owner)
                .Include(x => x.Tenant)
                .SingleOrDefaultAsync(x => x.Id == entity.Id);

            if (flatToUpdate != null)
            {
                flatToUpdate.Owner = entity.Owner;
                flatToUpdate.Images = entity.Images;
                flatToUpdate.Tenant = entity.Tenant;
                flatToUpdate.Floor = entity.Floor;
                flatToUpdate.Price = entity.Price;
                flatToUpdate.District = flatToUpdate.District;
                flatToUpdate.IsElevator = flatToUpdate.IsElevator;
                flatToUpdate.SquareMeters = flatToUpdate.SquareMeters;
                flatToUpdate.NumberOfRooms = flatToUpdate.SquareMeters;
                flatToUpdate.DateOfUpdate = DateTime.Now;

                if (entity.Address != null && flatToUpdate.Address != null)
                {
                    entity.Address.Id = flatToUpdate.Address.Id;
                        _rentContext.Entry(flatToUpdate.Address).CurrentValues.SetValues(entity.Address);
                    }
    
                    if (entity.Owner != null && flatToUpdate.Owner != null)
                    {
                        entity.Owner.Id = flatToUpdate.Owner.Id;
                        _rentContext.Entry(flatToUpdate.Owner).CurrentValues.SetValues(entity.Owner);
                    }
    
                    if (entity.Tenant != null && flatToUpdate.Tenant != null)
                    {
                        entity.Tenant.Id = flatToUpdate.Tenant.Id;
                        _rentContext.Entry(flatToUpdate.Tenant).CurrentValues.SetValues(entity.Tenant);
                    }
    
                    if (flatToUpdate.Images != null && entity.Images != null)
                    {
                        var imagesToUpdate = flatToUpdate.Images.ToList();
                        foreach (var image in imagesToUpdate)
                        {
                            foreach (var entityImage in entity.Images)
                            {
                                if (image.Id == entityImage.Id)
                                {
                                    _rentContext.Entry(imagesToUpdate).CurrentValues.SetValues(entity.Images);
                                }
                            }
                        }
                    }
    
                    await _rentContext.SaveChangesAsync();
            }
        }

        public async Task Delete(long id)
        {
            var flatToDelete = await _rentContext.Flat.SingleOrDefaultAsync(flat => flat.Id == id);
            if (flatToDelete != null)
            {
                _rentContext.Flat.Remove(flatToDelete);
                await _rentContext.SaveChangesAsync();
            }
        }
    }
}