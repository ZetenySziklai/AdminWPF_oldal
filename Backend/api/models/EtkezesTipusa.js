const {Model, DataTypes} = require("sequelize");

module.exports = (sequelize) => {
    class EtkezesTipusa extends Model {};

    EtkezesTipusa.init(
        {
            id: {
                type: DataTypes.INTEGER,
                primaryKey: true,
                autoIncrement: true,
                allowNull: false
            },
            nev: {
                type: DataTypes.STRING(50),
                allowNull: false
            }
        },
        {
            sequelize,
            modelName: "EtkezesTipusa",
            tableName: "etkezes_tipusa",
            createdAt: false,
            updatedAt: false,
            freezeTableName: true,
        }
    );
    return EtkezesTipusa;
}




